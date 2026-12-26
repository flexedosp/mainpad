<p align="center">
  <img src="assets/myconsolepad_icon.png" alt="MainPad Logo" width="120" />
</p>

<h1 align="center">MainPad (by Flex Bro)</h1>

<p align="center">
  <strong>Jadikan HP Android sebagai Virtual Xbox 360 Controller (XInput) untuk PC Windows &amp; Linux.</strong>
</p>

<p align="center">
  <a href="README.md">English</a> &bull; <strong>Bahasa Indonesia</strong>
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
> Mohon luangkan waktu untuk membaca panduan di bawah agar proses instalasi dan izin aplikasi (seperti izin Wi-Fi/Lokasi di Android) dipahami dengan benar.

## Tentang MainPad

**MainPad** adalah aplikasi lintas platform yang mengubah HP Android Anda menjadi **Xbox 360 Controller** asli di PC melalui jaringan **Wi-Fi**, **Hotspot bawaan**, maupun kabel **USB Tethering**. Karena dikenali di level driver sistem (**ViGEmBus** di Windows dan **`/dev/uinput`** di Linux), MainPad langsung kompatibel dengan **Steam**, **Roblox**, **Xbox Game Pass**, hingga berbagai emulator tanpa perlu konfigurasi ulang di setiap game.

### Filosofi Nama
**MainPad** adalah perpaduan Bahasa Indonesia dan Inggris: **`Main`** berarti *"bermain"* (*ayo main!*) sekaligus *"utama"* dalam bahasa Inggris, sedangkan **`Pad`** merujuk pada *Gamepad*. Gabungannya melambangkan gamepad praktis untuk langsung bermain menggunakan HP yang sudah ada di genggaman Anda.

---

## Fitur Utama

- **Latensi Super Rendah:** Menggunakan protokol biner **17-byte** lewat **UDP Socket** (`:39515` untuk data gamepad, `:39516` untuk *Auto-Discovery*).
- **Auto-Discovery & Hotspot Bawaan:**
  - HP otomatis menemukan PC di jaringan Wi-Fi yang sama (*MulticastLock* + *subnet broadcast*).
  - Di Windows & Linux tersedia fitur menyalakan Wi-Fi Hotspot bernama `MainPad-<NamaPC>` langsung dari aplikasi.
- **Multi-Touch Xbox Layout & Custom Editor:**
  - Lengkap dengan Analog Kiri/Kanan, D-Pad, A/B/X/Y, LB/RB, LT/RT, Back, Xbox Guide, dan Start.
  - Mode **Edit Layout**: geser posisi grup tombol (1 jari) dan ubah ukuran tombol (*pinch-to-resize* 2 jari atau tombol `−` / `+`), tersimpan otomatis di HP.
- **Efek Getar (*Rumble / Force Feedback*):** Sinyal getar XInput dari game PC diteruskan langsung ke motor getar HP Android.
- **Device Detector (1–4 Player) & Sinkronisasi Dua Arah:**
  - Memantau Slot Player `1–4`, nama perangkat, jenis koneksi (`Wi-Fi`/`USB`), alamat IP, baterai HP, dan status input terakhir.
  - Putus koneksi langsung tersinkronisasi dua arah (dan otomatis timeout dalam `2,5 detik` jika HP terputus mendadak).
- **Berjalan di Latar Belakang (*System Tray*):** Di Windows, menutup jendela (`X`) menyembunyikan aplikasi ke *System Tray* agar tetap aktif saat bermain game; klik kanan tray → **Quit** untuk keluar.
- **Dukungan Dua Bahasa:** Tersedia dalam **Bahasa Indonesia** dan **English** di Windows, Android, dan Website.

---

## Struktur Repositori

| Folder / File | Deskripsi |
| :--- | :--- |
| `windows/MyConsolePad.Windows/` | Aplikasi Receiver Desktop Windows (`.NET 10 WPF` + `Nefarius.ViGEm.Client` + Auto-Installer ViGEmBus + Hotspot + System Tray). |
| `windows/MyConsolePad.Installer/` | Wizard Installer Windows (`MainPadSetup.exe`) dengan deteksi *Update / Reinstall / Uninstall* & aturan Firewall otomatis. |
| `linux/MyConsolePad.Linux/` | Receiver Linux (`.NET 10` + `/dev/uinput` native `ioctl` + Hotspot `nmcli`). |
| `linux/DebPacker/` & `linux/build-deb.ps1` | Pembuat paket Debian installer (`mainpad_1.0.0_amd64.deb`). |
| `android/` | Aplikasi Controller Android (Kotlin + Multi-Touch `GamepadView` + `ScaleGestureDetector`). |
| `android-tv/` | Receiver eksperimental untuk Android TV (navigasi berbasis `AccessibilityService`). |
| `web/` | Website promosi & panduan instalasi (React + Vite + TypeScript, bilingual ID/EN). |
| `docs/PROTOCOL.md` | Spesifikasi protokol biner UDP antara Android dan PC. |
| `LICENSE` | Lisensi resmi **MIT License**. |

---

## Cara Instalasi & Penggunaan

Unduh installer versi terbaru dari **[GitHub Releases (Latest)](https://github.com/flexedosp/mainpad/releases/latest)**:
- **Windows:** [MainPadSetup-1.1.0.exe](https://github.com/flexedosp/mainpad/releases/latest/download/MainPadSetup-1.1.0.exe)
- **Linux (Ubuntu/Debian):** [mainpad_1.0.1_amd64.deb](https://github.com/flexedosp/mainpad/releases/latest/download/mainpad_1.0.1_amd64.deb)
- **Android:** [MainPad-1.1.0-beta.apk](https://github.com/flexedosp/mainpad/releases/latest/download/MainPad-1.1.0-beta.apk)

### 1. Windows
1. Jalankan **`MainPadSetup-1.1.0.exe`**.
2. Jika driver **ViGEmBus** belum terpasang, klik **Install ViGEmBus** di dalam aplikasi untuk mengunduh dan memasangnya secara otomatis.
3. Pastikan HP dan PC berada di Wi-Fi yang sama (atau klik **Nyalakan Hotspot** di MainPad).

### 2. Linux (Ubuntu / Debian)
```bash
sudo apt install ./mainpad_1.0.1_amd64.deb
sudo ufw allow 39515/udp && sudo ufw allow 39516/udp
mainpad
```
*(Gunakan `mainpad --hotspot` untuk menyalakan Wi-Fi Hotspot otomatis via `nmcli`.)*

### 3. Android
1. Pasang **`Main.Pad-beta.apk`** (minimal Android 8.0 Oreo).
2. Buka **MainPad**, ketuk **Cari PC Otomatis** (atau masukkan IP PC secara manual).
3. Ketuk **Edit Layout** di bar atas kapan saja untuk menggeser dan mengatur ukuran tombol.

> **Kenapa Android meminta izin Lokasi / Perangkat Wi-Fi Sekitar?**  
> MainPad **tidak pernah** melacak GPS atau lokasi Anda. Di Android 8–12, sistem Android mewajibkan izin Lokasi (`ACCESS_FINE_LOCATION`) semata-mata agar aplikasi bisa membaca nama Wi-Fi di sekitar untuk mendeteksi Hotspot `MainPad-*` dari PC. Jika izin ini Anda **Tolak**, MainPad tetap bisa menyambung normal lewat **Cari PC Otomatis** atau IP manual di Wi-Fi yang sama.

---

## Lisensi

Proyek ini dirilis di bawah lisensi **[MIT License](LICENSE)** — bebas digunakan, dimodifikasi, dan dibagikan dengan tetap menyertakan hak cipta **Flex Bro**.
