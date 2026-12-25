package com.myconsolepad.android.protocol

import java.nio.ByteBuffer
import java.nio.ByteOrder

object PacketType {
    const val HANDSHAKE: Byte = 0x01
    const val INPUT: Byte = 0x02
    const val HEARTBEAT: Byte = 0x03
    const val DISCONNECT: Byte = 0x04
    const val HANDSHAKE_ACK: Byte = 0x10
    const val RUMBLE: Byte = 0x11
    const val DISCOVERY_REQUEST: Byte = 0x20
    const val DISCOVERY_RESPONSE: Byte = 0x21
}

object ConnectionTransport {
    const val UNKNOWN: Byte = 0
    const val WIFI: Byte = 1
    const val USB: Byte = 2
}

object XboxButtonMask {
    const val NONE = 0
    const val DPAD_UP = 0x0001
    const val DPAD_DOWN = 0x0002
    const val DPAD_LEFT = 0x0004
    const val DPAD_RIGHT = 0x0008
    const val START = 0x0010
    const val BACK = 0x0020
    const val LEFT_THUMB = 0x0040
    const val RIGHT_THUMB = 0x0080
    const val LEFT_SHOULDER = 0x0100
    const val RIGHT_SHOULDER = 0x0200
    const val GUIDE = 0x0400
    const val A = 0x1000
    const val B = 0x2000
    const val X = 0x4000
    const val Y = 0x8000
}

data class GamepadState(
    val buttons: Int = 0,
    val leftTrigger: Int = 0,
    val rightTrigger: Int = 0,
    val leftStickX: Short = 0,
    val leftStickY: Short = 0,
    val rightStickX: Short = 0,
    val rightStickY: Short = 0
)

data class DiscoveredServer(
    val hostName: String,
    val ipAddress: String,
    val port: Int
)

object GamepadProtocol {
    const val DEFAULT_GAMEPAD_PORT = 39515
    const val DEFAULT_DISCOVERY_PORT = 39516
    private const val INPUT_PACKET_SIZE = 17
    private const val HEARTBEAT_PACKET_SIZE = 10

    fun buildDiscoveryRequest(): ByteArray =
        byteArrayOf(
            PacketType.DISCOVERY_REQUEST,
            'M'.code.toByte(),
            'C'.code.toByte(),
            'P'.code.toByte(),
            'D'.code.toByte()
        )

    fun parseDiscoveryResponse(data: ByteArray, length: Int, senderIp: String): DiscoveredServer? {
        if (length < 4 || data[0] != PacketType.DISCOVERY_RESPONSE) return null
        val buf = ByteBuffer.wrap(data, 0, length).order(ByteOrder.LITTLE_ENDIAN)
        buf.get() // type
        val port = buf.short.toInt() and 0xFFFF
        val nameLen = buf.get().toInt() and 0xFF
        if (nameLen == 0 || length < 4 + nameLen) return null
        val nameBytes = ByteArray(nameLen)
        buf.get(nameBytes)
        return DiscoveredServer(
            hostName = String(nameBytes, Charsets.UTF_8),
            ipAddress = senderIp,
            port = port
        )
    }

    fun buildHandshake(
        transport: Byte,
        batteryPercent: Byte,
        deviceId: String,
        deviceName: String
    ): ByteArray {
        val idBytes = deviceId.toByteArray(Charsets.UTF_8).take(64).toByteArray()
        val nameBytes = deviceName.toByteArray(Charsets.UTF_8).take(64).toByteArray()
        val buffer = ByteArray(5 + idBytes.size + nameBytes.size)
        buffer[0] = PacketType.HANDSHAKE
        buffer[1] = transport
        buffer[2] = batteryPercent
        buffer[3] = idBytes.size.toByte()
        idBytes.copyInto(buffer, destinationOffset = 4)
        buffer[4 + idBytes.size] = nameBytes.size.toByte()
        nameBytes.copyInto(buffer, destinationOffset = 5 + idBytes.size)
        return buffer
    }

    fun buildInput(sequence: Int, state: GamepadState): ByteArray {
        val buf = ByteBuffer.allocate(INPUT_PACKET_SIZE).order(ByteOrder.LITTLE_ENDIAN)
        buf.put(PacketType.INPUT)
        buf.putInt(sequence)
        buf.putShort(state.buttons.toShort())
        buf.put(state.leftTrigger.coerceIn(0, 255).toByte())
        buf.put(state.rightTrigger.coerceIn(0, 255).toByte())
        buf.putShort(state.leftStickX)
        buf.putShort(state.leftStickY)
        buf.putShort(state.rightStickX)
        buf.putShort(state.rightStickY)
        return buf.array()
    }

    fun buildHeartbeat(batteryPercent: Byte, timestampMs: Long): ByteArray {
        val buf = ByteBuffer.allocate(HEARTBEAT_PACKET_SIZE).order(ByteOrder.LITTLE_ENDIAN)
        buf.put(PacketType.HEARTBEAT)
        buf.put(batteryPercent)
        buf.putLong(timestampMs)
        return buf.array()
    }

    fun buildDisconnect(): ByteArray = byteArrayOf(PacketType.DISCONNECT)
}
