package com.myconsolepad.tv.network

import android.os.Build
import com.myconsolepad.tv.protocol.GamepadProtocol
import com.myconsolepad.tv.protocol.InputPacket
import com.myconsolepad.tv.protocol.PacketType
import com.myconsolepad.tv.service.MainPadAccessibilityService
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.delay
import kotlinx.coroutines.isActive
import kotlinx.coroutines.launch
import java.net.DatagramPacket
import java.net.DatagramSocket
import java.net.InetSocketAddress
import java.util.concurrent.ConcurrentHashMap

data class ConnectedPhone(
    val deviceId: String,
    val deviceName: String,
    val playerSlot: Int,
    val transport: Byte,
    val address: InetSocketAddress,
    val batteryPercent: Int,
    val lastSeenMs: Long,
    val lastInputSummary: String = "Idle"
)

class UdpReceiverServer(
    private val onDevicesChanged: (List<ConnectedPhone>) -> Unit
) {
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)
    private val sessions = ConcurrentHashMap<String, ConnectedPhone>()
    private val endpointToId = ConcurrentHashMap<InetSocketAddress, String>()

    private var gamepadSocket: DatagramSocket? = null
    private var discoverySocket: DatagramSocket? = null
    private var jobs = listOf<Job>()

    fun start() {
        if (gamepadSocket != null) return

        val gpSocket = DatagramSocket(GamepadProtocol.DEFAULT_GAMEPAD_PORT)
        val discSocket = DatagramSocket(GamepadProtocol.DEFAULT_DISCOVERY_PORT).apply {
            broadcast = true
        }
        gamepadSocket = gpSocket
        discoverySocket = discSocket

        jobs = listOf(
            scope.launch { receiveGamepadLoop(gpSocket) },
            scope.launch { receiveDiscoveryLoop(discSocket) },
            scope.launch { sweepTimeoutLoop() }
        )
    }

    fun disconnectSlot(slot: Int) {
        val target = sessions.values.firstOrNull { it.playerSlot == slot } ?: return
        removeSession(target.deviceId, notifyClient = true)
    }

    fun stop() {
        sessions.keys.toList().forEach { removeSession(it, notifyClient = true) }
        jobs.forEach { it.cancel() }
        jobs = emptyList()
        gamepadSocket?.close()
        discoverySocket?.close()
        gamepadSocket = null
        discoverySocket = null
    }

    private suspend fun receiveGamepadLoop(socket: DatagramSocket) {
        val buf = ByteArray(256)
        while (scope.isActive && !socket.isClosed) {
            try {
                val packet = DatagramPacket(buf, buf.size)
                socket.receive(packet)
                if (packet.length <= 0) continue

                val remote = InetSocketAddress(packet.address, packet.port)
                val now = System.currentTimeMillis()
                when (buf[0]) {
                    PacketType.HANDSHAKE -> {
                        val hs = GamepadProtocol.tryParseHandshake(buf, packet.length) ?: continue
                        val slot = handleHandshake(hs.deviceId, hs.deviceName, hs.transport, hs.batteryPercent, remote, now)
                        val ack = GamepadProtocol.buildHandshakeAck(slot)
                        socket.send(DatagramPacket(ack, ack.size, remote))
                    }
                    PacketType.INPUT -> {
                        val input = GamepadProtocol.tryParseInput(buf, packet.length) ?: continue
                        handleInput(input, remote, now)
                    }
                    PacketType.HEARTBEAT -> {
                        val hb = GamepadProtocol.tryParseHeartbeat(buf, packet.length) ?: continue
                        if (handleHeartbeat(hb.batteryPercent, remote, now)) {
                            val ack = GamepadProtocol.buildHeartbeatAck()
                            socket.send(DatagramPacket(ack, ack.size, remote))
                        }
                    }
                    PacketType.DISCONNECT -> {
                        val id = endpointToId[remote]
                        if (id != null) removeSession(id, notifyClient = false)
                    }
                }
            } catch (_: Exception) {
                // Ignore transient errors.
            }
        }
    }

    private suspend fun receiveDiscoveryLoop(socket: DatagramSocket) {
        val buf = ByteArray(64)
        val tvName = "${Build.MODEL} (Android TV)"
        while (scope.isActive && !socket.isClosed) {
            try {
                val packet = DatagramPacket(buf, buf.size)
                socket.receive(packet)
                if (GamepadProtocol.isDiscoveryRequest(buf, packet.length)) {
                    val resp = GamepadProtocol.buildDiscoveryResponse(tvName, GamepadProtocol.DEFAULT_GAMEPAD_PORT)
                    socket.send(DatagramPacket(resp, resp.size, packet.socketAddress))
                }
            } catch (_: Exception) {
                // Ignore transient errors.
            }
        }
    }

    private suspend fun sweepTimeoutLoop() {
        while (scope.isActive) {
            delay(500)
            val now = System.currentTimeMillis()
            val expired = sessions.values.filter { now - it.lastSeenMs > 6000L }.map { it.deviceId }
            expired.forEach { removeSession(it, notifyClient = true) }
        }
    }

    @Synchronized
    private fun handleHandshake(
        deviceId: String,
        deviceName: String,
        transport: Byte,
        battery: Int,
        remote: InetSocketAddress,
        now: Long
    ): Int {
        val existing = sessions[deviceId]
        if (existing != null) {
            endpointToId.remove(existing.address)
            val updated = existing.copy(
                deviceName = deviceName,
                transport = transport,
                address = remote,
                batteryPercent = battery,
                lastSeenMs = now
            )
            sessions[deviceId] = updated
            endpointToId[remote] = deviceId
            notifyUi()
            return existing.playerSlot
        }

        val usedSlots = sessions.values.map { it.playerSlot }.toSet()
        val freeSlot = (1..4).firstOrNull { it !in usedSlots } ?: return 0

        val phone = ConnectedPhone(
            deviceId = deviceId,
            deviceName = deviceName,
            playerSlot = freeSlot,
            transport = transport,
            address = remote,
            batteryPercent = battery,
            lastSeenMs = now
        )
        sessions[deviceId] = phone
        endpointToId[remote] = deviceId
        notifyUi()
        return freeSlot
    }

    private fun handleInput(input: InputPacket, remote: InetSocketAddress, now: Long) {
        val id = endpointToId[remote] ?: return
        val existing = sessions[id] ?: return
        sessions[id] = existing.copy(
            lastSeenMs = now,
            lastInputSummary = "0x${input.buttons.toString(16).uppercase()}"
        )
        MainPadAccessibilityService.instance?.handleGamepadInput(input)
        notifyUi()
    }

    private fun handleHeartbeat(battery: Int, remote: InetSocketAddress, now: Long): Boolean {
        val id = endpointToId[remote] ?: return false
        val existing = sessions[id] ?: return false
        sessions[id] = existing.copy(
            lastSeenMs = now,
            batteryPercent = if (battery in 0..100) battery else existing.batteryPercent
        )
        notifyUi()
        return true
    }

    @Synchronized
    private fun removeSession(deviceId: String, notifyClient: Boolean) {
        val removed = sessions.remove(deviceId) ?: return
        endpointToId.remove(removed.address)
        if (notifyClient) {
            val socket = gamepadSocket
            if (socket != null && !socket.isClosed) {
                try {
                    val bye = GamepadProtocol.buildDisconnect()
                    socket.send(DatagramPacket(bye, bye.size, removed.address))
                } catch (_: Exception) {
                    // Best-effort disconnect packet.
                }
            }
        }
        notifyUi()
    }

    private fun notifyUi() {
        onDevicesChanged(sessions.values.sortedBy { it.playerSlot })
    }
}
