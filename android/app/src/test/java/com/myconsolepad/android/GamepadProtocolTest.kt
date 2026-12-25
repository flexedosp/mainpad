package com.myconsolepad.android

import com.myconsolepad.android.protocol.ConnectionTransport
import com.myconsolepad.android.protocol.GamepadProtocol
import com.myconsolepad.android.protocol.GamepadState
import com.myconsolepad.android.protocol.PacketType
import com.myconsolepad.android.protocol.XboxButtonMask
import org.junit.Assert.assertEquals
import org.junit.Test
import java.nio.ByteBuffer
import java.nio.ByteOrder

class GamepadProtocolTest {

    @Test
    fun buildInput_encodesLittleEndian17Bytes() {
        val state = GamepadState(
            buttons = XboxButtonMask.A or XboxButtonMask.RIGHT_SHOULDER,
            leftTrigger = 128,
            rightTrigger = 255,
            leftStickX = -16000,
            leftStickY = 32767,
            rightStickX = 1000,
            rightStickY = -2000
        )

        val bytes = GamepadProtocol.buildInput(sequence = 42, state = state)
        assertEquals(17, bytes.size)

        val buf = ByteBuffer.wrap(bytes).order(ByteOrder.LITTLE_ENDIAN)
        assertEquals(PacketType.INPUT, buf.get())
        assertEquals(42, buf.int)
        assertEquals((XboxButtonMask.A or XboxButtonMask.RIGHT_SHOULDER).toShort(), buf.short)
        assertEquals(128.toByte(), buf.get())
        assertEquals(255.toByte(), buf.get())
        assertEquals((-16000).toShort(), buf.short)
        assertEquals(32767.toShort(), buf.short)
        assertEquals(1000.toShort(), buf.short)
        assertEquals((-2000).toShort(), buf.short)
    }

    @Test
    fun buildHandshake_encodesDeviceIdAndName() {
        val bytes = GamepadProtocol.buildHandshake(
            transport = ConnectionTransport.WIFI,
            batteryPercent = 88,
            deviceId = "android-123",
            deviceName = "Samsung A54"
        )

        assertEquals(PacketType.HANDSHAKE, bytes[0])
        assertEquals(ConnectionTransport.WIFI, bytes[1])
        assertEquals(88.toByte(), bytes[2])
        assertEquals("android-123".length.toByte(), bytes[3])
    }
}
