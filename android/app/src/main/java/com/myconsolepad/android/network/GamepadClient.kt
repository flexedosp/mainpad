package com.myconsolepad.android.network

import android.content.Context
import android.net.wifi.WifiManager
import android.os.Build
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
import java.net.SocketTimeoutException
import java.util.concurrent.atomic.AtomicInteger

class GamepadClient(
    private val context: Context? = null,
    private val onRumble: (largeMotor: Int, smallMotor: Int) -> Unit,
    private val onDisconnected: (reason: String) -> Unit
) {
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)
    private var socket: DatagramSocket? = null
    private var wifiLock: WifiManager.WifiLock? = null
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

                fun sendDiscoveryBurst() {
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
                }

                sendDiscoveryBurst()
                var rebroadcastAt = System.currentTimeMillis() + 450L

                val deadline = System.currentTimeMillis() + timeoutMs
                val buffer = ByteArray(256)
                while (System.currentTimeMillis() < deadline) {
                    if (rebroadcastAt > 0L && System.currentTimeMillis() >= rebroadcastAt) {
                        sendDiscoveryBurst()
                        rebroadcastAt = 0L
                    }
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
            soTimeout = 450
        }

        val handshake = GamepadProtocol.buildHandshake(
            transport = transport,
            batteryPercent = batteryProvider(),
            deviceId = deviceId,
            deviceName = deviceName
        )
        val handshakeTarget = InetSocketAddress(address, port)
        udpSocket.send(DatagramPacket(handshake, handshake.size, handshakeTarget))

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
            } catch (_: SocketTimeoutException) {
                // Retry handshake on transient UDP packet loss during Wi-Fi connect.
                try {
                    udpSocket.send(DatagramPacket(handshake, handshake.size, handshakeTarget))
                } catch (_: Exception) {
                    // Continue until deadline.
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
        acquireWifiLock()
        targetAddress = address
        targetPort = port
        assignedSlot = slot
        lastServerSeenMs = System.currentTimeMillis()
        sequence.set(0)

        val channel = Channel<GamepadState>(Channel.CONFLATED)
        inputChannel = channel

        receiveJob = scope.launch { receiveLoop(udpSocket) }
        heartbeatJob = scope.launch {
            heartbeatLoop(udpSocket, address, port, handshake, batteryProvider)
        }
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
        releaseWifiLock()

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
        reconnectHandshake: ByteArray,
        batteryProvider: () -> Byte
    ) {
        while (scope.isActive && !udpSocket.isClosed) {
            val silentMs = System.currentTimeMillis() - lastServerSeenMs
            if (silentMs > 12000L) {
                disconnect(sendBye = false)
                withContext(Dispatchers.Main) {
                    onDisconnected("PC tidak merespons (timeout).")
                }
                break
            }

            try {
                if (silentMs >= 3500L) {
                    // Attempt silent re-handshake in case Wi-Fi dropped or host restarted.
                    udpSocket.send(DatagramPacket(reconnectHandshake, reconnectHandshake.size, address, port))
                }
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

    private fun acquireWifiLock() {
        val appContext = context?.applicationContext ?: return
        try {
            val wifiManager = appContext.getSystemService(Context.WIFI_SERVICE) as? WifiManager ?: return
            val mode = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                WifiManager.WIFI_MODE_FULL_LOW_LATENCY
            } else {
                @Suppress("DEPRECATION")
                WifiManager.WIFI_MODE_FULL_HIGH_PERF
            }
            val lock = wifiManager.createWifiLock(mode, "MainPad:LowLatencyLock").apply {
                setReferenceCounted(false)
                acquire()
            }
            wifiLock = lock
        } catch (_: Exception) {
            // Best-effort lock; continue even if OEM restricts Wi-Fi locks.
        }
    }

    private fun releaseWifiLock() {
        try {
            if (wifiLock?.isHeld == true) {
                wifiLock?.release()
            }
        } catch (_: Exception) {
            // Ignore release errors.
        } finally {
            wifiLock = null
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
