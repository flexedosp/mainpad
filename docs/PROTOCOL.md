# MyConsolePad Binary UDP Protocol

Default Ports:
- **Gamepad Data & Handshake:** UDP `27015`
- **Auto-Discovery Broadcast:** UDP `27016`

All multi-byte integers are **Little-Endian**.

## Packet Types

| Type | Name | Direction | Purpose |
| :--- | :--- | :--- | :--- |
| `0x01` | `Handshake` | Android -> Windows | Identify device (`DeviceId`, `DeviceName`, `Transport`, `Battery`) |
| `0x02` | `Input` | Android -> Windows | Controller state (buttons, triggers, analog sticks) |
| `0x03` | `Heartbeat` | Android -> Windows | Keep-alive + battery + ping timestamp (every ~1s) |
| `0x04` | `Disconnect` | Android -> Windows | Graceful disconnect |
| `0x10` | `HandshakeAck` | Windows -> Android | Assigned player slot (`1..4`, or `0` if full) |
| `0x11` | `Rumble` | Windows -> Android | Force-feedback motors (`LargeMotor`, `SmallMotor`) |
| `0x20` | `DiscoveryRequest` | Android -> Broadcast | Magic `"MCPD"` (`0x4D 0x43 0x50 0x44`) |
| `0x21` | `DiscoveryResponse` | Windows -> Android | Server name + port |

## 1. Handshake (`0x01`)
- `[0]` `byte` Type = `0x01`
- `[1]` `byte` Transport (`1` = Wi-Fi, `2` = USB)
- `[2]` `byte` BatteryPercent (`0..100`, `255` = unknown)
- `[3]` `byte` DeviceIdLength (`N`, 1..64 UTF-8 bytes)
- `[4..4+N]` `utf8` DeviceId
- `[4+N]` `byte` DeviceNameLength (`M`, 1..64 UTF-8 bytes)
- `[5+N..5+N+M]` `utf8` DeviceName

## 2. Input (`0x02`) — Fixed 17 bytes
- `[0]` `byte` Type = `0x02`
- `[1..5]` `uint32` SequenceNumber
- `[5..7]` `ushort` ButtonsBitmask
- `[7]` `byte` LeftTrigger (`0..255`)
- `[8]` `byte` RightTrigger (`0..255`)
- `[9..11]` `int16` LeftStickX (`-32768..32767`)
- `[11..13]` `int16` LeftStickY (`-32768..32767`)
- `[13..15]` `int16` RightStickX (`-32768..32767`)
- `[15..17]` `int16` RightStickY (`-32768..32767`)

### Buttons Bitmask (`ushort`)
- `0x0001`: DPad Up
- `0x0002`: DPad Down
- `0x0004`: DPad Left
- `0x0008`: DPad Right
- `0x0010`: Start
- `0x0020`: Back
- `0x0040`: Left Thumb (L3)
- `0x0080`: Right Thumb (R3)
- `0x0100`: Left Shoulder (LB)
- `0x0200`: Right Shoulder (RB)
- `0x0400`: Guide (Xbox button)
- `0x1000`: A
- `0x2000`: B
- `0x4000`: X
- `0x8000`: Y

## 3. Heartbeat (`0x03`)
- `[0]` `byte` Type = `0x03`
- `[1]` `byte` BatteryPercent (`0..100`, `255` = unknown)
- `[2..10]` `int64` ClientTimestampMs
