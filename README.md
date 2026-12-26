<p align="center">
  <img src="assets/myconsolepad_icon.png" alt="MainPad Logo" width="120" />
</p>

<h1 align="center">MainPad (by Flex Bro)</h1>

<p align="center">
  <strong>Turn your Android phone into a Virtual Xbox 360 Controller (XInput) for Windows &amp; Linux.</strong>
</p>

<p align="center">
  <strong>English</strong> &bull; <a href="README.id.md">Bahasa Indonesia</a>
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-blue.svg" alt="License: MIT" /></a>
  <img src="https://img.shields.io/badge/Windows-10%2F11%20(.NET%2010)-0078D6" alt="Windows" />
  <img src="https://img.shields.io/badge/Linux-uinput%20(amd64)-FCC624" alt="Linux" />
  <img src="https://img.shields.io/badge/Android-8.0%2B%20(Kotlin)-3DDC84" alt="Android" />
  <img src="https://img.shields.io/badge/Protocol-Binary%20UDP%2039515-orange" alt="Protocol" />
</p>

---

> [!NOTE]
> Please take some time to read the guide below so installation and app permissions (such as Android Wi-Fi/Location discovery) are clearly understood.

## About MainPad

**MainPad** is a cross-platform application that turns your Android phone into a native **Xbox 360 Controller** on your PC over **Wi-Fi**, a built-in **Mobile Hotspot**, or **USB Tethering**. Because it operates at the system driver level (**ViGEmBus** on Windows and **`/dev/uinput`** on Linux), MainPad works seamlessly with **Steam**, **Roblox**, **Xbox Game Pass**, and emulators without extra per-game configuration.

### Name Philosophy
**MainPad** blends Indonesian and English: **`Main`** means *"to play"* in Indonesian (*ayo main!*) as well as *"primary"* in English, while **`Pad`** refers to a *Gamepad*. Together, it represents a gamepad made to jump straight into play using the phone already in your hand.

---

## Key Features

- **Ultra-Low Latency:** Streams compact **17-byte** binary packets over **UDP** (`:39515` for controller input, `:39516` for Auto-Discovery).
- **Auto-Discovery & Built-in Hotspot:**
  - Automatically discovers PCs on the same Wi-Fi network (`MulticastLock` + subnet broadcast).
  - Includes a built-in `MainPad-<PCName>` Wi-Fi Hotspot toggle on Windows and Linux.
- **Multi-Touch Xbox Layout & Custom Editor:**
  - Full Xbox 360 layout: Left/Right Analog Sticks, D-Pad, A/B/X/Y, LB/RB, LT/RT, Back, Xbox Guide, and Start.
  - **Edit Layout** mode: drag control groups with 1 finger and resize them with 2-finger pinch-to-resize (or `−` / `+` buttons), saved persistently on your phone.
- **Rumble / Force Feedback:** Forwards XInput vibration signals from PC games straight to your phone's vibrator.
- **Device Detector (1–4 Players) & Two-Way Sync:**
  - Tracks Player slots `1–4`, device name, connection type (`Wi-Fi`/`USB`), IP address, battery level, and last input.
  - Instant two-way disconnect synchronization (plus `2.5s` automatic timeout recovery).
- **Background System Tray (Windows):** Closing the window (`X`) minimizes MainPad to the System Tray so it stays active while gaming; right-click tray → **Quit** to exit.
- **Bilingual Support:** Available in **English** and **Bahasa Indonesia** across Windows, Android, and the promotional website.

---

## Repository Structure

| Path | Description |
| :--- | :--- |
| `windows/MyConsolePad.Windows/` | Windows Desktop Receiver (`.NET 10 WPF` + `Nefarius.ViGEm.Client` + ViGEmBus Auto-Installer + Hotspot + System Tray). |
| `windows/MyConsolePad.Installer/` | Windows Setup Wizard (`MainPadSetup.exe`) with Update / Reinstall / Uninstall detection & Firewall setup. |
| `linux/MyConsolePad.Linux/` | Linux Receiver (`.NET 10` + native `/dev/uinput` `ioctl` + `nmcli` Hotspot). |
| `linux/DebPacker/` & `linux/build-deb.ps1` | Debian `.deb` packager (`mainpad_1.0.0_amd64.deb`). |
| `android/` | Android Controller App (Kotlin + Multi-Touch `GamepadView` + `ScaleGestureDetector`). |
| `android-tv/` | Experimental Android TV Receiver (`AccessibilityService` navigation). |
| `web/` | Promotional & installation guide website (React + Vite + TypeScript, bilingual EN/ID). |
| `docs/PROTOCOL.md` | Binary UDP protocol specification between Android and PC. |
| `LICENSE` | Official **MIT License**. |

---

## Installation & Usage

Download the latest installers from **[GitHub Releases (Latest)](https://github.com/flexedosp/mainpad/releases/latest)**:
- **Windows:** [MainPadSetup-1.2.0.exe](https://github.com/flexedosp/mainpad/releases/latest/download/MainPadSetup-1.2.0.exe)
- **Linux (Ubuntu/Debian):** [mainpad_1.0.1_amd64.deb](https://github.com/flexedosp/mainpad/releases/latest/download/mainpad_1.0.1_amd64.deb)
- **Android:** [MainPad-1.2.0-beta.apk](https://github.com/flexedosp/mainpad/releases/latest/download/MainPad-1.2.0-beta.apk)

### 1. Windows
1. Run **`MainPadSetup-1.2.0.exe`**.
2. If **ViGEmBus** is not installed yet, click **Install ViGEmBus** inside MainPad to download and install it automatically.
3. Connect your phone and PC to the same Wi-Fi (or click **Turn On Hotspot** in MainPad).

### 2. Linux (Ubuntu / Debian)
```bash
sudo apt install ./mainpad_1.0.1_amd64.deb
sudo ufw allow 39515/udp && sudo ufw allow 39516/udp
mainpad
```
*(Pass `--hotspot` to automatically start a Wi-Fi Hotspot via `nmcli`.)*

### 3. Android
1. Install **`Main.Pad-beta.apk`** (Android 8.0 Oreo or newer).
2. Open **MainPad** and tap **Find PC Auto** (or enter the PC IP manually).
3. Tap **Edit Layout** in the top bar anytime to drag and resize button groups.

> **Why does Android ask for Location / Nearby Wi-Fi permission?**  
> MainPad **never** tracks your GPS or physical location. On Android 8–12, Google requires Location permission (`ACCESS_FINE_LOCATION`) solely to scan nearby Wi-Fi names so MainPad can detect `MainPad-*` hotspots created by your PC. Even if you **Deny** this permission, MainPad still connects normally via **Find PC Auto** or manual IP on the same Wi-Fi.

---

## License

This project is licensed under the **[MIT License](LICENSE)** — free to use, modify, and distribute with attribution to **Flex Bro**.
