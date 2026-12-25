package com.myconsolepad.tv.protocol

import java.nio.ByteBuffer
import java.nio.ByteOrder

object PacketType {
    const val HANDSHAKE: Byte = 0x01
    const val INPUT: Byte = 0x02
    const val HEARTBEAT: Byte = 0x03
    const val DISCONNECT: Byte = 0x04
    const val HANDSHAKE_ACK: Byte = 0x10
    const val DISCOVERY_REQUEST: Byte = 0x20
    const val DISCOVERY_RESPONSE: Byte = 0x21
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

data class HandshakePacket(
    val transport: Byte,
    val batteryPercent: Int,
    val deviceId: String,
    val deviceName: String
)

data class InputPacket(
    val sequence: Int,
    val buttons: Int,
    val leftTrigger: Int,
    val rightTrigger: Int,
    val leftStickX: Short,
    val leftStickY: Short,
    val rightStickX: Short,
    val rightStickY: Short
)

data class HeartbeatPacket(
    val batteryPercent: Int,
    val timestampMs: Long
)

object GamepadProtocol {
    const val DEFAULT_GAMEPAD_PORT = 39515
    const val DEFAULT_DISCOVERY_PORT = 39516

    fun tryParseHandshake(data: ByteArray, length: Int): HandshakePacket? {
        if (length < 6 || data[0] != PacketType.HANDSHAKE) return null
        val transport = data[1]
        val battery = data[2].toInt() and 0xFF
        val idLen = data[3].toInt() and 0xFF
        if (idLen == 0 || idLen > 64 || length < 4 + idLen + 1) return null
        val deviceId = String(data, 4, idLen, Charsets.UTF_8)
        val nameLen = data[4 + idLen].toInt() and 0xFF
        if (nameLen == 0 || nameLen > 64 || length < 5 + idLen + nameLen) return null
        val deviceName = String(data, 5 + idLen, nameLen, Charsets.UTF_8)
        return HandshakePacket(transport, battery, deviceId, deviceName)
    }

    fun tryParseInput(data: ByteArray, length: Int): InputPacket? {
        if (length < 17 || data[0] != PacketType.INPUT) return null
        val buf = ByteBuffer.wrap(data, 0, length).order(ByteOrder.LITTLE_ENDIAN)
        buf.get()
        return InputPacket(
            sequence = buf.int,
            buttons = buf.short.toInt() and 0xFFFF,
            leftTrigger = buf.get().toInt() and 0xFF,
            rightTrigger = buf.get().toInt() and 0xFF,
            leftStickX = buf.short,
            leftStickY = buf.short,
            rightStickX = buf.short,
            rightStickY = buf.short
        )
    }

    fun tryParseHeartbeat(data: ByteArray, length: Int): HeartbeatPacket? {
        if (length < 10 || data[0] != PacketType.HEARTBEAT) return null
        val buf = ByteBuffer.wrap(data, 0, length).order(ByteOrder.LITTLE_ENDIAN)
        buf.get()
        val battery = buf.get().toInt() and 0xFF
        val timestamp = buf.long
        return HeartbeatPacket(battery, timestamp)
    }

    fun isDiscoveryRequest(data: ByteArray, length: Int): Boolean =
        length >= 5 &&
            data[0] == PacketType.DISCOVERY_REQUEST &&
            data[1] == 'M'.code.toByte() &&
            data[2] == 'C'.code.toByte() &&
            data[3] == 'P'.code.toByte() &&
            data[4] == 'D'.code.toByte()

    fun buildHandshakeAck(slot: Int): ByteArray =
        byteArrayOf(PacketType.HANDSHAKE_ACK, slot.toByte())

    fun buildHeartbeatAck(): ByteArray =
        byteArrayOf(PacketType.HEARTBEAT)

    fun buildDisconnect(): ByteArray =
        byteArrayOf(PacketType.DISCONNECT)

    fun buildDiscoveryResponse(hostName: String, gamepadPort: Int): ByteArray {
        val nameBytes = hostName.toByteArray(Charsets.UTF_8).take(64).toByteArray()
        val buf = ByteBuffer.allocate(4 + nameBytes.size).order(ByteOrder.LITTLE_ENDIAN)
        buf.put(PacketType.DISCOVERY_RESPONSE)
        buf.putShort(gamepadPort.toShort())
        buf.put(nameBytes.size.toByte())
        buf.put(nameBytes)
        return buf.array()
    }
}
