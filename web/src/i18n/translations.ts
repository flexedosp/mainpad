export type Lang = 'id' | 'en'

export const translations = {
  id: {
    nav: {
      features: 'Fitur',
      platform: 'Platform',
      guide: 'Panduan Instalasi',
      cta: 'Cara Install',
    },
    hero: {
      titleStart: 'Main Game PC Pakai HP?',
      titleEnd: 'Aja.',
      subtitle:
        'Jadikan HP Android sebagai stik Xbox 360 asli untuk Steam, Roblox, dan game PC lainnya di Windows maupun Linux—tanpa kabel lewat Wi-Fi atau Hotspot bawaan.',
      btnGuide: 'Panduan Instalasi',
      btnFeatures: 'Pelajari Fitur',
      previewCaption: 'Layout Xbox 360 Multi-Touch + Drag & Resize',
    },
    features: {
      badge: 'Fitur Unggulan',
      title: 'Dirancang untuk Gaming Responsif',
      subtitle:
        'Dibangun dari nol dengan protokol biner ringan agar setiap gerakan analog dan tombol terasa instan.',
      items: [
        {
          title: 'Latensi Super Rendah',
          desc: 'Mengirim paket biner 17-byte lewat UDP Socket (:39515) untuk respon tombol dan analog seketika.',
        },
        {
          title: 'Wi-Fi, Hotspot & USB',
          desc: 'Auto-Discovery otomatis di Wi-Fi yang sama, tombol Hotspot bawaan di Windows, atau via USB Tethering.',
        },
        {
          title: 'Custom Layout & Pinch Resize',
          desc: 'Geser posisi tombol sesuka hati dan cubit dua jari untuk mengatur ukuran setiap grup tombol di HP.',
        },
        {
          title: 'Efek Getar (Rumble)',
          desc: 'Menerima sinyal getar XInput langsung dari game di PC sehingga HP ikut bergetar saat bermain.',
        },
        {
          title: 'Device Detector (1–4 Player)',
          desc: 'Pantau nama HP, jenis koneksi, baterai, dan slot Player 1–4 dengan sinkronisasi putus dua arah.',
        },
        {
          title: 'Jalan di Latar Belakang',
          desc: 'Di Windows, aplikasi tetap aktif di System Tray saat jendela ditutup hingga Anda memilih Quit.',
        },
      ],
    },
    platforms: {
      badge: 'Ekosistem',
      title: 'Tersedia di Lintas Platform',
      subtitle:
        'Pasang Receiver di PC Anda dan Controller di HP Android, lalu sambungkan dalam hitungan detik.',
      roleHost: 'PC Receiver (Host)',
      roleController: 'Controller (Gamepad)',
      downloadBtn: 'Download Installer',
    },
    steps: {
      badge: 'Cepat & Praktis',
      title: 'Mulai Bermain dalam 3 Langkah',
      subtitle: 'Tanpa konfigurasi rumit, langsung terbaca di Steam dan Roblox.',
      items: [
        {
          title: 'Install di PC & HP',
          desc: 'Jalankan installer MainPad di PC (Windows atau Linux) dan pasang aplikasinya di HP Android.',
        },
        {
          title: 'Sambungkan Jaringan',
          desc: 'Gunakan Wi-Fi yang sama, nyalakan Hotspot MainPad langsung dari PC, atau colok kabel USB Tethering.',
        },
        {
          title: 'Mainkan Game Favorit',
          desc: 'Buka Steam, Roblox, atau emulator. PC langsung mendeteksi HP Anda sebagai Xbox 360 Controller!',
        },
      ],
    },
    guide: {
      backHome: 'Kembali ke Beranda',
      badge: 'Dokumentasi Resmi MainPad',
      title: 'Panduan Instalasi & Penggunaan',
      subtitle:
        'Ikuti langkah-langkah berikut untuk memasang MainPad di PC (Windows / Linux) dan HP Android Anda hingga siap bermain di Steam, Roblox, maupun emulator.',
      winTitle: '1. Instalasi di Windows',
      winDownload: 'Download MainPadSetup-1.2.0.exe',
      winSteps: [
        'Jalankan MainPadSetup-1.2.0.exe lalu klik Install Sekarang. Installer otomatis memasang aplikasi, membuat shortcut Desktop/Start Menu, dan membuka Windows Firewall permanen untuk port UDP 39515 & 39516 (Public & Private) sehingga tidak perlu Run as Administrator setiap kali main.',
        'Jika memakai versi portabel atau HP gagal terdeteksi, buka Settings di MainPad Windows lalu klik tombol Buka Firewall (1x Admin untuk UDP 39515–39516) cukup sekali saja.',
        'Saat MainPad terbuka, cek kartu DRIVER XBOX (VIGEMBUS). Jika belum terpasang, klik Install ViGEmBus agar driver diunduh dan dipasang otomatis.',
        'Jika tidak ada jaringan Wi-Fi, klik Nyalakan Hotspot untuk membuat Wi-Fi bernama MainPad-<NamaPC> beserta password-nya.',
        'Berjalan di latar belakang: Menutup jendela (X) akan menyembunyikan MainPad ke System Tray. Klik kanan ikon tray lalu pilih Quit jika ingin keluar penuh.',
      ],
      linuxTitle: '2. Instalasi di Linux (Ubuntu / Debian)',
      linuxDownload: 'Download mainpad_1.0.1_amd64.deb',
      linuxSteps: [
        'Pasang paket Debian dengan perintah berikut (otomatis memuat modul kernel /dev/uinput dan aturan udev):',
        'Jika firewall ufw aktif, izinkan port UDP:',
        'Jalankan mainpad dari terminal atau menu aplikasi (tambahkan --hotspot untuk menyalakan hotspot otomatis lewat nmcli).',
      ],
      androidTitle: '3. Instalasi & Koneksi di HP Android',
      androidDownload: 'Download MainPad-1.2.0-beta.apk',
      androidSteps: [
        'Install MainPad-1.2.0-beta.apk di HP Android (Android 8.0 Oreo ke atas).',
        'Pastikan HP dan PC berada di Wi-Fi yang sama, tersambung ke Hotspot MainPad dari PC, atau gunakan kabel USB Tethering.',
        'Buka MainPad di HP, lalu ketuk Cari PC Otomatis (atau masukkan alamat IP PC secara manual) untuk langsung masuk ke layar gamepad.',
        'Catatan Izin Lokasi: Jika Android meminta izin Lokasi / Wi-Fi sekitar, itu hanya dipakai untuk mendeteksi nama Hotspot MainPad-* dari PC (bukan melacak GPS). Jika ditolak pun, aplikasi tetap bisa tersambung normal di Wi-Fi yang sama.',
      ],
      tipsBadge: 'Tips Bermain',
      tipsTitle: '4. Mengatur Layout & Mulai Bermain',
      tips: [
        'Ubah Posisi & Ukuran Tombol: Ketuk Edit Layout di bar atas saat terhubung. Geser tombol dengan 1 jari, cubit/rentangkan 2 jari (pinch-to-resize) atau tekan − / +, lalu ketuk Simpan.',
        'Cek di Windows: Tekan Win + R, ketik joy.cpl untuk memastikan Controller (Xbox 360 For Windows) sudah terdeteksi.',
        'Steam, Roblox & Game Lain: Buka game Anda dan langsung mainkan—efek getar (Rumble) akan otomatis diteruskan ke HP Anda.',
      ],
    },
    philosophy: {
      badge: 'Filosofi Nama',
      title: 'Main + Pad',
      desc: 'Perpaduan Bahasa Indonesia dan Inggris: "Main" berarti bermain (sekaligus utama), dan "Pad" adalah Gamepad—stik praktis untuk langsung main pakai HP di genggaman Anda.',
    },
    footer: 'Dibuat oleh',
  },
  en: {
    nav: {
      features: 'Features',
      platform: 'Platforms',
      guide: 'Install Guide',
      cta: 'How to Install',
    },
    hero: {
      titleStart: 'Play PC Games With Your Phone?',
      titleEnd: 'Just Use MainPad.',
      subtitle:
        'Turn your Android phone into a real Xbox 360 controller for Steam, Roblox, and PC games on Windows & Linux—wirelessly over Wi-Fi or built-in Hotspot.',
      btnGuide: 'Install Guide',
      btnFeatures: 'Explore Features',
      previewCaption: 'Multi-Touch Xbox 360 Layout + Drag & Resize',
    },
    features: {
      badge: 'Core Features',
      title: 'Built for Responsive Gaming',
      subtitle:
        'Engineered from scratch with a lightweight binary protocol so every stick movement and button press feels instant.',
      items: [
        {
          title: 'Ultra-Low Latency',
          desc: 'Streams compact 17-byte binary packets over UDP Socket (:39515) for instant button and analog response.',
        },
        {
          title: 'Wi-Fi, Hotspot & USB',
          desc: 'Automatic PC discovery on the same Wi-Fi, built-in Windows Hotspot toggle, or USB Tethering.',
        },
        {
          title: 'Custom Layout & Pinch Resize',
          desc: 'Drag buttons anywhere you like and pinch with two fingers to resize each control group on your phone.',
        },
        {
          title: 'Rumble / Force Feedback',
          desc: 'Receives XInput vibration signals directly from PC games so your phone rumbles in sync with the action.',
        },
        {
          title: 'Device Detector (1–4 Players)',
          desc: 'Monitor phone names, connection type, battery level, and Player 1–4 slots with two-way disconnect sync.',
        },
        {
          title: 'Runs in Background',
          desc: 'On Windows, closing the window minimizes MainPad to the System Tray until you explicitly choose Quit.',
        },
      ],
    },
    platforms: {
      badge: 'Ecosystem',
      title: 'Cross-Platform Ready',
      subtitle:
        'Install the Receiver on your PC and the Controller on your Android phone, then connect in seconds.',
      roleHost: 'PC Receiver (Host)',
      roleController: 'Controller (Gamepad)',
      downloadBtn: 'Download Installer',
    },
    steps: {
      badge: 'Fast & Simple',
      title: 'Start Playing in 3 Steps',
      subtitle: 'Zero complicated setup—instantly recognized by Steam and Roblox.',
      items: [
        {
          title: 'Install on PC & Phone',
          desc: 'Run the MainPad installer on your PC (Windows or Linux) and install the app on your Android phone.',
        },
        {
          title: 'Connect Network',
          desc: 'Use the same Wi-Fi, turn on the MainPad Hotspot straight from your PC, or plug in via USB Tethering.',
        },
        {
          title: 'Launch Your Game',
          desc: 'Open Steam, Roblox, or any emulator. Your PC detects your phone as a native Xbox 360 Controller!',
        },
      ],
    },
    guide: {
      backHome: 'Back to Home',
      badge: 'Official MainPad Docs',
      title: 'Installation & Usage Guide',
      subtitle:
        'Follow these steps to install MainPad on your PC (Windows / Linux) and Android phone so you are ready to play Steam, Roblox, and emulators.',
      winTitle: '1. Installing on Windows',
      winDownload: 'Download MainPadSetup-1.2.0.exe',
      winSteps: [
        'Run MainPadSetup-1.2.0.exe and click Install Sekarang. The wizard installs the app, creates Desktop/Start Menu shortcuts, and adds a permanent Windows Firewall rule for UDP ports 39515 & 39516 (Public & Private) so you do not need Run as Administrator every time.',
        'If using the portable build or your phone cannot connect, open Settings in MainPad Windows and click Allow Firewall (1x Admin for UDP 39515–39516) once.',
        'When MainPad opens, check the XBOX DRIVER (VIGEMBUS) card. If not installed yet, click Install ViGEmBus to automatically download and install it.',
        'If there is no Wi-Fi router nearby, click Nyalakan Hotspot to start a Wi-Fi network named MainPad-<PCName> with its password shown.',
        'Background mode: Closing the window (X) hides MainPad to the System Tray. Right-click the tray icon and choose Quit to exit completely.',
      ],
      linuxTitle: '2. Installing on Linux (Ubuntu / Debian)',
      linuxDownload: 'Download mainpad_1.0.1_amd64.deb',
      linuxSteps: [
        'Install the Debian package with the command below (automatically loads /dev/uinput and udev rules):',
        'If ufw firewall is active, allow the UDP ports:',
        'Run mainpad from the terminal or app menu (add --hotspot to start a hotspot automatically via nmcli).',
      ],
      androidTitle: '3. Installing & Connecting on Android',
      androidDownload: 'Download MainPad-1.2.0-beta.apk',
      androidSteps: [
        'Install MainPad-1.2.0-beta.apk on your Android phone (Android 8.0 Oreo or newer).',
        'Make sure your phone and PC are on the same Wi-Fi, connected to the MainPad Hotspot, or linked via USB Tethering.',
        'Open MainPad on your phone and tap Cari PC Otomatis (or enter the PC IP manually) to enter gamepad mode.',
        'Location Permission Note: If Android asks for Location / Nearby Wi-Fi permission, it is only used to detect MainPad-* hotspot names from your PC (never GPS tracking). Even if denied, the app still connects normally on the same Wi-Fi.',
      ],
      tipsBadge: 'Pro Tips',
      tipsTitle: '4. Customizing Layout & Playing',
      tips: [
        'Move & Resize Controls: Tap Edit Layout in the top bar while connected. Drag with 1 finger, pinch with 2 fingers (or use − / +), then tap Simpan.',
        'Verify on Windows: Press Win + R, type joy.cpl to confirm Controller (Xbox 360 For Windows) is active.',
        'Steam, Roblox & More: Launch your game and play—vibration (Rumble) effects are forwarded straight to your phone.',
      ],
    },
    philosophy: {
      badge: 'Name Philosophy',
      title: 'Main + Pad',
      desc: 'A blend of Indonesian and English: "Main" means to play in Indonesian (and primary in English), while "Pad" stands for Gamepad—made to jump straight into gaming with your phone.',
    },
    footer: 'Built by',
  },
} as const
