# MainPad — Versi Linux (`uinput`)

Penerima UDP untuk mengubah HP Android (`Main Pad-beta.apk`) menjadi **Virtual Xbox 360 Controller** di Linux menggunakan modul kernel bawaan **`/dev/uinput`** (tanpa driver tambahan).

## Persiapan di Linux

1. Beri izin akses `/dev/uinput` sekali saja:
   ```bash
   chmod +x install-udev.sh
   ./install-udev.sh
   ```
   *(Lalu logout/login ulang agar keanggotaan grup `input` aktif).*

2. Buka port firewall jika memakai `ufw`:
   ```bash
   sudo ufw allow 27015/udp
   sudo ufw allow 27016/udp
   ```

## Menjalankan

```bash
./mainpad-linux
```

Untuk menyalakan Wi-Fi Hotspot `MainPad-<Hostname>` otomatis saat startup (membutuhkan `nmcli` / NetworkManager):
```bash
./mainpad-linux --hotspot
```

Perintah interaktif saat berjalan:
- `l` — Lihat daftar HP yang terhubung (Player 1–4).
- `h` — Nyalakan Mobile Hotspot `MainPad-...`.
- `d <slot>` — Putuskan Player tertentu (misal `d 1`) dan sinkron ke Android.
- `q` — Keluar.
