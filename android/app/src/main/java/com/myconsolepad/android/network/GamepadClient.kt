package com.myconsolepad.android.network

import com.myconsolepad.android.protocol.DiscoveredServer
import com.myconsolepad.android.protocol.GamepadProtocol
import com.myconsolepad.android.protocol.GamepadState
import com.myconsolepad.android.protocol.PacketType
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.channels.Channel
import kotlinx.coroutines.delay
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext
import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.NetworkInterface
import java.util.concurrent.atomic.AtomicInteger

class GamepadClient(
    private val onRumble: (largeMotor: Int, smallMotor: Int) -> Unit,
    private val onDisconnected: (reason: String) -> Unit
) {
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)
    private var socket: DatagramSocket? = null
    private var targetAddress: InetAddress? = null
    private var targetPort: Int = GamepadProtocol.DEFAULT_GAMEPAD_PORT
    private var receiveJob: Job? = null
    private var heartbeatJob: Job? = null
    private var sendJob: Job? = null
    private var inputChannel: Channel<GamepadState>? = null
    private val sequence = AtomicInteger(0)

    @Volatile
    private var intentionallyClosed = false

    @Volatile
    var assignedSlot: Int = 0
        private set

    @Volatile
    private var lastServerSeenMs: Long = 0L

    val isConnected: Boolean
        get() = socket != null && assignedSlot in 1..4

    suspend fun discoverServers(
        timeoutMs: Int = 1500,
        extraTargets: List<String> = listOf("192.168.137.1")
    ): List<DiscoveredServer> =
        withContext(Dispatchers.IO) {
            val found = linkedMapOf<String, DiscoveredServer>()
            DatagramSocket().use { discoverySocket ->
                discoverySocket.broadcast = true
                discoverySocket.soTimeout = 350

                val request = GamepadProtocol.buildDiscoveryRequest()
                val subnetBroadcasts = getSubnetBroadcastAddresses()
                val targets = (listOf("255.255.255.255") + subnetBroadcasts + extraTargets).distinct()
                for (host in targets) {
                    try {
                        discoverySocket.send(
                            DatagramPacket(
                                request,
                                request.size,
                                InetAddress.getByName(host),
                                GamepadProtocol.DEFAULT_DISCOVERY_PORT
                            )
                        )
                    } catch (_: Exception) {
                        // Ignore unreachable target host.
                    }
                }

                val deadline = System.currentTimeMillis() + timeoutMs
                val buffer = ByteArray(256)
                while (System.currentTimeMillis() < deadline) {
                    try {
                        val incoming = DatagramPacket(buffer, buffer.size)
                        discoverySocket.receive(incoming)
                        val senderIp = incoming.address.hostAddress ?: continue
                        val parsed = GamepadProtocol.parseDiscoveryResponse(
                            incoming.data,
                            incoming.length,
                            senderIp
                        )
                        if (parsed != null) {
                            found[senderIp] = parsed
                        }
                    } catch (_: Exception) {
                        // Socket timeout slice elapsed; continue until deadline.
                    }
                }
            }
            found.values.toList()
        }

    suspend fun connect(
        hostIp: String,
        port: Int,
        deviceId: String,
        deviceName: String,
        transport: Byte,
        batteryProvider: () -> Byte
    ): Int = withContext(Dispatchers.IO) {
        disconnect()

        val address = InetAddress.getByName(hostIp)
        val udpSocket = DatagramSocket().apply {
            soTimeout = 2000
        }

        val handshake = GamepadProtocol.buildHandshake(
            transport = transport,
            batteryPercent = batteryProvider(),
            deviceId = deviceId,
            deviceName = deviceName
        )
        udpSocket.send(DatagramPacket(handshake, handshake.size, InetSocketAddress(address, port)))

        val ackBuf = ByteArray(16)
        val ackPacket = DatagramPacket(ackBuf, ackBuf.size)
        val deadline = System.currentTimeMillis() + 2500L
        var slot = 0
        var lastByte: Int? = null
        while (System.currentTimeMillis() < deadline) {
            try {
                udpSocket.receive(ackPacket)
                if (ackPacket.length >= 2 && ackBuf[0] == PacketType.HANDSHAKE_ACK) {
                    slot = ackBuf[1].toInt() and 0xFF
                    break
                }
                if (ackPacket.length > 0) {
                    lastByte = ackBuf[0].toInt() and 0xFF
                }
            } catch (ex: Exception) {
                udpSocket.close()
                throw ex
            }
        }

        if (slot == 0 && lastByte != null) {
            udpSocket.close()
            throw IllegalStateException("Respons handshake tidak valid (byte=0x${lastByte.toString(16)}).")
        }
        if (slot == 0) {
            udpSocket.close()
            throw IllegalStateException("Timeout menunggu respons handshake dari PC (pastikan Firewall UDP 39515 terbuka).")
        }
        if (slot !in 1..4) {
            udpSocket.close()
            throw IllegalStateException("Slot player di PC penuh (maksimal 4 HP).")
        }

        udpSocket.soTimeout = 0
        intentionallyClosed = false
        socket = udpSocket
        targetAddress = address
        targetPort = port
        assignedSlot = slot
        lastServerSeenMs = System.currentTimeMillis()
        sequence.set(0)

        val channel = Channel<GamepadState>(Channel.CONFLATED)
        inputChannel = channel

        receiveJob = scope.launch { receiveLoop(udpSocket) }
        heartbeatJob = scope.launch { heartbeatLoop(udpSocket, address, port, batteryProvider) }
        sendJob = scope.launch { sendLoop(udpSocket, address, port, channel) }
        slot
    }

    fun sendInput(state: GamepadState) {
        inputChannel?.trySend(state)
    }

    private suspend fun sendLoop(
        udpSocket: DatagramSocket,
        address: InetAddress,
        port: Int,
        channel: Channel<GamepadState>
    ) {
        for (state in channel) {
            if (udpSocket.isClosed || intentionallyClosed) break
            val payload = GamepadProtocol.buildInput(sequence.incrementAndGet(), state)
            try {
                udpSocket.send(DatagramPacket(payload, payload.size, address, port))
            } catch (_: Exception) {
                // Ignore transient send errors on individual frames.
            }
        }
    }

    fun disconnect(sendBye: Boolean = true) {
        intentionallyClosed = true
        val currentSocket = socket
        val address = targetAddress
        val port = targetPort
        assignedSlot = 0
        socket = null
        targetAddress = null

        inputChannel?.close()
        inputChannel = null
        sendJob?.cancel()
        receiveJob?.cancel()
        heartbeatJob?.cancel()
        sendJob = null
        receiveJob = null
        heartbeatJob = null

        if (currentSocket != null) {
            if (sendBye && address != null) {
                scope.launch {
                    try {
                        val bye = GamepadProtocol.buildDisconnect()
                        repeat(2) {
                            currentSocket.send(DatagramPacket(bye, bye.size, address, port))
                        }
                    } catch (_: Exception) {
                        // Best-effort disconnect packet.
                    } finally {
                        currentSocket.close()
                    }
                }
            } else {
                currentSocket.close()
            }
        }
    }

    private suspend fun receiveLoop(udpSocket: DatagramSocket) {
        val buffer = ByteArray(64)
        while (scope.isActive && !udpSocket.isClosed) {
            try {
                val packet = DatagramPacket(buffer, buffer.size)
                udpSocket.receive(packet)
                if (packet.length <= 0) continue

                lastServerSeenMs = System.currentTimeMillis()
                when (buffer[0]) {
                    PacketType.RUMBLE -> if (packet.length >= 3) {
                        val large = buffer[1].toInt() and 0xFF
                        val small = buffer[2].toInt() and 0xFF
                        try {
                            onRumble(large, small)
                        } catch (_: Exception) {
                            // Never let rumble handler break the UDP receive loop.
                        }
                    }
                    PacketType.DISCONNECT -> {
                        disconnect(sendBye = false)
                        withContext(Dispatchers.Main) {
                            onDisconnected("Diputuskan oleh Windows.")
                        }
                        break
                    }
                }
            } catch (_: Exception) {
                if (!intentionallyClosed && !udpSocket.isClosed) {
                    disconnect(sendBye = false)
                    withContext(Dispatchers.Main) {
                        onDisconnected("Koneksi ke PC terputus.")
                    }
                }
                break
            }
        }
    }

    private suspend fun heartbeatLoop(
        udpSocket: DatagramSocket,
        address: InetAddress,
        port: Int,
        batteryProvider: () -> Byte
    ) {
        while (scope.isActive && !udpSocket.isClosed) {
            if (System.currentTimeMillis() - lastServerSeenMs > 8000L) {
                disconnect(sendBye = false)
                withContext(Dispatchers.Main) {
                    onDisconnected("PC tidak merespons (timeout).")
                }
                break
            }

            try {
                val hb = GamepadProtocol.buildHeartbeat(
                    batteryPercent = batteryProvider(),
                    timestampMs = System.currentTimeMillis()
                )
                udpSocket.send(DatagramPacket(hb, hb.size, address, port))
            } catch (_: Exception) {
                // Ignore transient heartbeat errors.
            }
            delay(500)
        }
    }

    private fun getSubnetBroadcastAddresses(): List<String> {
        val result = mutableListOf<String>()
        try {
            val interfaces = NetworkInterface.getNetworkInterfaces() ?: return emptyList()
            for (ni in interfaces) {
                if (!ni.isUp || ni.isLoopback) continue
                for (ifAddr in ni.interfaceAddresses) {
                    val broadcast = ifAddr.broadcast?.hostAddress ?: continue
                    result.add(broadcast)
                }
            }
        } catch (_: Exception) {
            // Ignore interface enumeration failures.
        }
        return result
    }
}
