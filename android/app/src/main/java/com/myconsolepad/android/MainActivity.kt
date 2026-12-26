package com.myconsolepad.android

import android.Manifest
import android.annotation.SuppressLint
import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.IntentFilter
import android.content.pm.PackageManager
import android.graphics.Color
import android.net.wifi.WifiManager
import android.os.BatteryManager
import android.os.Build
import android.os.Bundle
import android.os.VibrationEffect
import android.os.Vibrator
import android.os.VibratorManager
import android.provider.Settings
import android.view.InputDevice
import android.view.KeyEvent
import android.view.MotionEvent
import android.view.View
import android.view.WindowManager
import android.widget.Button
import android.widget.EditText
import android.widget.FrameLayout
import android.widget.LinearLayout
import android.widget.RadioButton
import android.widget.RadioGroup
import android.widget.ScrollView
import android.widget.TextView
import java.net.NetworkInterface
import androidx.appcompat.app.AlertDialog
import androidx.appcompat.app.AppCompatActivity
import androidx.core.view.WindowCompat
import androidx.core.view.WindowInsetsCompat
import androidx.core.view.WindowInsetsControllerCompat
import androidx.lifecycle.lifecycleScope
import com.myconsolepad.android.network.GamepadClient
import com.myconsolepad.android.protocol.ConnectionTransport
import com.myconsolepad.android.protocol.GamepadProtocol
import com.myconsolepad.android.protocol.GamepadState
import com.myconsolepad.android.protocol.XboxButtonMask
import com.myconsolepad.android.ui.GamepadView
import kotlinx.coroutines.launch

class MainActivity : AppCompatActivity() {

    private lateinit var connectContainer: ScrollView
    private lateinit var gamepadContainer: FrameLayout
    private lateinit var gamepadView: GamepadView
    private lateinit var statusText: TextView
    private lateinit var connectedBadgeText: TextView
    private lateinit var discoveredListContainer: LinearLayout
    private lateinit var manualIpContainer: LinearLayout
    private lateinit var ipEditText: EditText
    private lateinit var transportGroup: RadioGroup
    private lateinit var radioWifiAuto: RadioButton
    private lateinit var radioUsb: RadioButton
    private lateinit var radioWifiManual: RadioButton
    private lateinit var usbStatusText: TextView
    private lateinit var usbConnectButton: Button
    private lateinit var scanButton: Button
    private lateinit var connectManualButton: Button
    private lateinit var settingsButton: Button
    private lateinit var editLayoutButton: Button
    private lateinit var resetLayoutButton: Button
    private lateinit var scaleDownButton: Button
    private lateinit var scaleUpButton: Button
    private var activePlayerSlot: Int = 1

    private lateinit var client: GamepadClient
    private lateinit var deviceId: String
    private var hardwareState = GamepadState()
    private var wifiLock: WifiManager.WifiLock? = null
    private var usbReceiverRegistered = false

    private val usbStateReceiver = object : BroadcastReceiver() {
        override fun onReceive(context: Context?, intent: Intent?) {
            updateUsbStatusUi(intent)
        }
    }

    @SuppressLint("HardwareIds")
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        AppStrings.init(this)
        setContentView(R.layout.activity_main)

        connectContainer = findViewById(R.id.connectContainer)
        gamepadContainer = findViewById(R.id.gamepadContainer)
        gamepadView = findViewById(R.id.gamepadView)
        statusText = findViewById(R.id.statusText)
        connectedBadgeText = findViewById(R.id.connectedBadgeText)
        discoveredListContainer = findViewById(R.id.discoveredListContainer)
        manualIpContainer = findViewById(R.id.manualIpContainer)
        ipEditText = findViewById(R.id.ipEditText)
        transportGroup = findViewById(R.id.transportGroup)
        radioWifiAuto = findViewById(R.id.radioWifiAuto)
        radioUsb = findViewById(R.id.radioUsb)
        radioWifiManual = findViewById(R.id.radioWifiManual)
        usbStatusText = findViewById(R.id.usbStatusText)
        usbConnectButton = findViewById(R.id.usbConnectButton)
        scanButton = findViewById(R.id.scanButton)
        connectManualButton = findViewById(R.id.connectManualButton)
        settingsButton = findViewById(R.id.settingsButton)
        editLayoutButton = findViewById(R.id.editLayoutButton)
        resetLayoutButton = findViewById(R.id.resetLayoutButton)
        scaleDownButton = findViewById(R.id.scaleDownButton)
        scaleUpButton = findViewById(R.id.scaleUpButton)

        deviceId = Settings.Secure.getString(contentResolver, Settings.Secure.ANDROID_ID)
            ?: "android-${Build.MODEL}"

        client = GamepadClient(
            context = applicationContext,
            onRumble = { large, small -> triggerRumble(large, small) },
            onDisconnected = { reason -> showConnectScreen(reason) }
        )

        gamepadView.onStateChanged = { state ->
            client.sendInput(state)
        }

        gamepadView.onEditSelectionChanged = { label, scalePercent ->
            if (gamepadView.isEditMode) {
                connectedBadgeText.text = if (label != null && scalePercent != null) {
                    "$label • $scalePercent%"
                } else {
                    "Ketuk/geser tombol untuk atur posisi & ukuran"
                }
            }
        }

        scaleDownButton.setOnClickListener { gamepadView.adjustSelectedScale(-0.1f) }
        scaleUpButton.setOnClickListener { gamepadView.adjustSelectedScale(0.1f) }

        scanButton.setOnClickListener { scanForServers() }
        usbConnectButton.setOnClickListener { connectViaUsb() }
        transportGroup.setOnCheckedChangeListener { _, _ ->
            updateTransportUi()
        }
        connectManualButton.setOnClickListener {
            val ip = ipEditText.text.toString().trim()
            if (ip.isEmpty()) {
                statusText.text = "Masukkan alamat IP PC terlebih dahulu."
                return@setOnClickListener
            }
            connectToServer(ip, GamepadProtocol.DEFAULT_GAMEPAD_PORT)
        }

        editLayoutButton.setOnClickListener {
            val enteringEdit = !gamepadView.isEditMode
            gamepadView.isEditMode = enteringEdit
            if (enteringEdit) {
                editLayoutButton.text = "Simpan"
                resetLayoutButton.visibility = View.VISIBLE
                scaleDownButton.visibility = View.VISIBLE
                scaleUpButton.visibility = View.VISIBLE
                connectedBadgeText.text = "Ketuk/geser tombol untuk atur posisi & ukuran"
            } else {
                gamepadView.saveLayout()
                editLayoutButton.text = "Edit Layout"
                resetLayoutButton.visibility = View.GONE
                scaleDownButton.visibility = View.GONE
                scaleUpButton.visibility = View.GONE
                connectedBadgeText.text = "Player $activePlayerSlot • Terhubung"
            }
        }

        resetLayoutButton.setOnClickListener {
            gamepadView.resetLayout()
        }

        findViewById<Button>(R.id.disconnectButton).setOnClickListener {
            gamepadView.isEditMode = false
            client.disconnect()
            showConnectScreen("Terputus dari PC.")
        }

        settingsButton.setOnClickListener {
            showSettingsDialog()
        }

        applyLanguage()
        requestWifiScanPermissionIfNeeded()
        scanForServers()
    }

    override fun onDestroy() {
        super.onDestroy()
        releaseWifiLock()
        client.disconnect()
    }

    override fun dispatchKeyEvent(event: KeyEvent): Boolean {
        if (client.isConnected && !gamepadView.isEditMode && handleHardwareKey(event)) {
            return true
        }
        return super.dispatchKeyEvent(event)
    }

    override fun onGenericMotionEvent(event: MotionEvent): Boolean {
        if (client.isConnected && !gamepadView.isEditMode &&
            (event.source and InputDevice.SOURCE_JOYSTICK) == InputDevice.SOURCE_JOYSTICK &&
            event.action == MotionEvent.ACTION_MOVE
        ) {
            val lx = axisToShort(event.getAxisValue(MotionEvent.AXIS_X))
            val ly = axisToShort(-event.getAxisValue(MotionEvent.AXIS_Y))
            val rx = axisToShort(event.getAxisValue(MotionEvent.AXIS_Z))
            val ry = axisToShort(-event.getAxisValue(MotionEvent.AXIS_RZ))
            val lt = (event.getAxisValue(MotionEvent.AXIS_LTRIGGER).coerceIn(0f, 1f) * 255f).toInt()
            val rt = (event.getAxisValue(MotionEvent.AXIS_RTRIGGER).coerceIn(0f, 1f) * 255f).toInt()

            var mask = hardwareState.buttons
            val hatX = event.getAxisValue(MotionEvent.AXIS_HAT_X)
            val hatY = event.getAxisValue(MotionEvent.AXIS_HAT_Y)
            mask = mask and (XboxButtonMask.DPAD_LEFT or XboxButtonMask.DPAD_RIGHT or XboxButtonMask.DPAD_UP or XboxButtonMask.DPAD_DOWN).inv()
            if (hatX < -0.5f) mask = mask or XboxButtonMask.DPAD_LEFT
            if (hatX > 0.5f) mask = mask or XboxButtonMask.DPAD_RIGHT
            if (hatY < -0.5f) mask = mask or XboxButtonMask.DPAD_UP
            if (hatY > 0.5f) mask = mask or XboxButtonMask.DPAD_DOWN

            hardwareState = hardwareState.copy(
                buttons = mask,
                leftTrigger = lt,
                rightTrigger = rt,
                leftStickX = lx,
                leftStickY = ly,
                rightStickX = rx,
                rightStickY = ry
            )
            client.sendInput(hardwareState)
            return true
        }
        return super.onGenericMotionEvent(event)
    }

    private fun handleHardwareKey(event: KeyEvent): Boolean {
        val bit = when (event.keyCode) {
            KeyEvent.KEYCODE_BUTTON_A, KeyEvent.KEYCODE_DPAD_CENTER -> XboxButtonMask.A
            KeyEvent.KEYCODE_BUTTON_B -> XboxButtonMask.B
            KeyEvent.KEYCODE_BUTTON_X -> XboxButtonMask.X
            KeyEvent.KEYCODE_BUTTON_Y -> XboxButtonMask.Y
            KeyEvent.KEYCODE_BUTTON_L1 -> XboxButtonMask.LEFT_SHOULDER
            KeyEvent.KEYCODE_BUTTON_R1 -> XboxButtonMask.RIGHT_SHOULDER
            KeyEvent.KEYCODE_BUTTON_START -> XboxButtonMask.START
            KeyEvent.KEYCODE_BUTTON_SELECT -> XboxButtonMask.BACK
            KeyEvent.KEYCODE_BUTTON_MODE -> XboxButtonMask.GUIDE
            KeyEvent.KEYCODE_BUTTON_THUMBL -> XboxButtonMask.LEFT_THUMB
            KeyEvent.KEYCODE_BUTTON_THUMBR -> XboxButtonMask.RIGHT_THUMB
            KeyEvent.KEYCODE_DPAD_UP -> XboxButtonMask.DPAD_UP
            KeyEvent.KEYCODE_DPAD_DOWN -> XboxButtonMask.DPAD_DOWN
            KeyEvent.KEYCODE_DPAD_LEFT -> XboxButtonMask.DPAD_LEFT
            KeyEvent.KEYCODE_DPAD_RIGHT -> XboxButtonMask.DPAD_RIGHT
            else -> return false
        }

        val updated = when (event.action) {
            KeyEvent.ACTION_DOWN -> hardwareState.buttons or bit
            KeyEvent.ACTION_UP -> hardwareState.buttons and bit.inv()
            else -> return true
        }

        if (updated != hardwareState.buttons) {
            hardwareState = hardwareState.copy(buttons = updated)
            client.sendInput(hardwareState)
        }
        return true
    }

    private fun axisToShort(value: Float): Short =
        (value.coerceIn(-1f, 1f) * 32767f).toInt().coerceIn(-32768, 32767).toShort()

    private fun scanForServers() {
        scanButton.isEnabled = false
        statusText.text = "Mencari PC MainPad di jaringan..."
        discoveredListContainer.removeAllViews()

        val nearbyHotspots = detectNearbyMainPadHotspots()
        val gatewayIp = getWifiGatewayIp()
        val extraTargets = listOfNotNull("192.168.137.1", gatewayIp).distinct()

        lifecycleScope.launch {
            val wifiManager = applicationContext.getSystemService(Context.WIFI_SERVICE) as? WifiManager
            val lock = try {
                wifiManager?.createMulticastLock("MainPadDiscovery")?.apply {
                    setReferenceCounted(false)
                    acquire()
                }
            } catch (_: Exception) {
                null
            }
            val servers = try {
                client.discoverServers(extraTargets = extraTargets)
            } catch (_: Exception) {
                emptyList()
            } finally {
                try {
                    if (lock?.isHeld == true) lock.release()
                } catch (_: Exception) {
                    // Ignore release errors.
                }
            }

            scanButton.isEnabled = true
            if (servers.isEmpty()) {
                if (nearbyHotspots.isNotEmpty()) {
                    statusText.text = "Hotspot MainPad terdeteksi (${nearbyHotspots.joinToString()}). Hubungkan Wi-Fi HP ke hotspot tersebut lalu klik Cari PC Otomatis."
                    for (ssid in nearbyHotspots) {
                        val wifiBtn = Button(this@MainActivity).apply {
                            text = "Buka Wi-Fi & Sambung ke $ssid"
                            setOnClickListener {
                                startActivity(Intent(Settings.ACTION_WIFI_SETTINGS))
                            }
                        }
                        discoveredListContainer.addView(wifiBtn)
                    }
                } else {
                    statusText.text = "PC tidak ditemukan otomatis. Masukkan IP manual atau nyalakan Hotspot di MainPad Windows."
                }
                return@launch
            }

            statusText.text = "Ditemukan ${servers.size} PC MainPad. Ketuk untuk menyambung:"
            for (server in servers) {
                val tag = if (server.ipAddress == "192.168.137.1") " [Hotspot MainPad]" else ""
                val btn = Button(this@MainActivity).apply {
                    text = "${server.hostName}$tag (${server.ipAddress}:${server.port})"
                    setOnClickListener { connectToServer(server.ipAddress, server.port) }
                }
                discoveredListContainer.addView(btn)
            }
        }
    }

    private fun requestWifiScanPermissionIfNeeded() {
        val perm = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            Manifest.permission.NEARBY_WIFI_DEVICES
        } else {
            Manifest.permission.ACCESS_FINE_LOCATION
        }
        if (checkSelfPermission(perm) != PackageManager.PERMISSION_GRANTED) {
            requestPermissions(arrayOf(perm), 1001)
        }
    }

    @Suppress("DEPRECATION")
    private fun detectNearbyMainPadHotspots(): List<String> {
        val perm = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            Manifest.permission.NEARBY_WIFI_DEVICES
        } else {
            Manifest.permission.ACCESS_FINE_LOCATION
        }
        if (checkSelfPermission(perm) != PackageManager.PERMISSION_GRANTED) {
            return emptyList()
        }

        val wifiManager = applicationContext.getSystemService(Context.WIFI_SERVICE) as? WifiManager
            ?: return emptyList()
        return try {
            wifiManager.scanResults
                .mapNotNull { it.SSID }
                .filter { it.startsWith("MainPad-", ignoreCase = true) }
                .distinct()
        } catch (_: Exception) {
            emptyList()
        }
    }

    @Suppress("DEPRECATION")
    private fun getWifiGatewayIp(): String? {
        val wifiManager = applicationContext.getSystemService(Context.WIFI_SERVICE) as? WifiManager
            ?: return null
        val gw = wifiManager.dhcpInfo?.gateway ?: return null
        if (gw == 0) return null
        return "${gw and 0xFF}.${gw shr 8 and 0xFF}.${gw shr 16 and 0xFF}.${gw shr 24 and 0xFF}"
    }

    private fun connectToServer(ip: String, port: Int) {
        statusText.text = "Menyambungkan ke $ip:$port..."
        connectManualButton.isEnabled = false
        scanButton.isEnabled = false
        usbConnectButton.isEnabled = false

        val transport = if (radioUsb.isChecked) ConnectionTransport.USB else ConnectionTransport.WIFI
        val deviceName = "${Build.MANUFACTURER} ${Build.MODEL}".trim()

        lifecycleScope.launch {
            try {
                val slot = client.connect(
                    hostIp = ip,
                    port = port,
                    deviceId = deviceId,
                    deviceName = deviceName,
                    transport = transport,
                    batteryProvider = { readBatteryPercent() }
                )
                showGamepadScreen(slot)
            } catch (ex: Exception) {
                statusText.text = "Gagal menyambung: ${ex.message}"
            } finally {
                connectManualButton.isEnabled = true
                scanButton.isEnabled = true
                usbConnectButton.isEnabled = true
            }
        }
    }

    private fun showGamepadScreen(slot: Int) {
        activePlayerSlot = slot
        gamepadView.isEditMode = false
        editLayoutButton.text = "Edit Layout"
        resetLayoutButton.visibility = View.GONE
        scaleDownButton.visibility = View.GONE
        scaleUpButton.visibility = View.GONE
        connectContainer.visibility = View.GONE
        gamepadContainer.visibility = View.VISIBLE
        connectedBadgeText.text = "Player $slot • Terhubung"
        window.addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        acquireWifiLock()
        setImmersiveMode(true)
    }

    private fun showConnectScreen(message: String) {
        window.clearFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON)
        releaseWifiLock()
        gamepadContainer.visibility = View.GONE
        connectContainer.visibility = View.VISIBLE
        statusText.text = message
        setImmersiveMode(false)
    }

    @Suppress("DEPRECATION")
    private fun acquireWifiLock() {
        try {
            if (wifiLock?.isHeld == true) return
            val wm = applicationContext.getSystemService(Context.WIFI_SERVICE) as? WifiManager ?: return
            val mode = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.Q) {
                WifiManager.WIFI_MODE_FULL_LOW_LATENCY
            } else {
                WifiManager.WIFI_MODE_FULL_HIGH_PERF
            }
            wifiLock = wm.createWifiLock(mode, "MainPadGamingLock").apply {
                setReferenceCounted(false)
                acquire()
            }
        } catch (_: Exception) {
            // Ignore if device restricts WifiLock.
        }
    }

    private fun releaseWifiLock() {
        try {
            if (wifiLock?.isHeld == true) {
                wifiLock?.release()
            }
        } catch (_: Exception) {
            // Ignore release errors.
        }
    }

    private fun setImmersiveMode(enabled: Boolean) {
        WindowCompat.setDecorFitsSystemWindows(window, !enabled)
        val controller = WindowInsetsControllerCompat(window, window.decorView)
        if (enabled) {
            controller.hide(WindowInsetsCompat.Type.systemBars())
            controller.systemBarsBehavior =
                WindowInsetsControllerCompat.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE
        } else {
            controller.show(WindowInsetsCompat.Type.systemBars())
        }
    }

    private fun applyLanguage() {
        radioWifiAuto.text = AppStrings.t("Wi-Fi Otomatis", "Wi-Fi Auto")
        radioUsb.text = AppStrings.t("USB Tethering", "USB Tethering")
        radioWifiManual.text = AppStrings.t("Wi-Fi Manual", "Wi-Fi Manual")
        scanButton.text = AppStrings.t("Cari PC Otomatis", "Find PC Auto")
        usbConnectButton.text = AppStrings.t("Hubungkan via USB", "Connect via USB")
        connectManualButton.text = AppStrings.t("Hubungkan", "Connect")
        ipEditText.hint = AppStrings.t("IP PC (contoh: 192.168.1.10)", "PC IP (e.g. 192.168.1.10)")
        settingsButton.text = AppStrings.t("Pengaturan", "Settings")
        findViewById<Button>(R.id.disconnectButton).text = AppStrings.t("Putuskan", "Disconnect")
        editLayoutButton.text = if (gamepadView.isEditMode) {
            AppStrings.t("Simpan", "Save")
        } else {
            AppStrings.t("Edit Layout", "Edit Layout")
        }
        resetLayoutButton.text = AppStrings.t("Reset", "Reset")
        if (!client.isConnected) {
            updateTransportUi()
        } else {
            updateUsbStatusUi()
        }
    }

    override fun onResume() {
        super.onResume()
        if (!usbReceiverRegistered) {
            val filter = IntentFilter("android.hardware.usb.action.USB_STATE")
            if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
                registerReceiver(usbStateReceiver, filter, Context.RECEIVER_NOT_EXPORTED)
            } else {
                @Suppress("DEPRECATION")
                registerReceiver(usbStateReceiver, filter)
            }
            usbReceiverRegistered = true
        }
        updateUsbStatusUi()
    }

    override fun onPause() {
        if (usbReceiverRegistered) {
            try {
                unregisterReceiver(usbStateReceiver)
            } catch (_: Exception) {
                // Ignore if already unregistered.
            }
            usbReceiverRegistered = false
        }
        super.onPause()
    }

    private fun updateTransportUi() {
        val isWifiAuto = radioWifiAuto.isChecked
        val isUsbMode = radioUsb.isChecked
        val isWifiManual = radioWifiManual.isChecked

        scanButton.visibility = if (isWifiAuto) View.VISIBLE else View.GONE
        discoveredListContainer.visibility = if (isWifiAuto) View.VISIBLE else View.GONE
        usbStatusText.visibility = if (isUsbMode) View.VISIBLE else View.GONE
        usbConnectButton.visibility = if (isUsbMode) View.VISIBLE else View.GONE
        manualIpContainer.visibility = if (isWifiManual) View.VISIBLE else View.GONE

        if (!client.isConnected) {
            statusText.text = when {
                isUsbMode -> AppStrings.t(
                    "Mode USB Tethering: sambungkan kabel USB & aktifkan USB Tethering.",
                    "USB Tethering mode: plug USB cable & enable USB Tethering."
                )
                isWifiManual -> AppStrings.t(
                    "Mode Wi-Fi Manual: masukkan IP PC lalu ketuk Hubungkan.",
                    "Manual Wi-Fi mode: enter PC IP and tap Connect."
                )
                else -> AppStrings.t(
                    "Mode Wi-Fi Otomatis: ketuk Cari PC Otomatis di jaringan yang sama.",
                    "Auto Wi-Fi mode: tap Find PC Auto on the same network."
                )
            }
        }
        if (isUsbMode) {
            updateUsbStatusUi()
        }
    }

    private fun connectViaUsb() {
        usbConnectButton.isEnabled = false
        statusText.text = AppStrings.t(
            "Mencari PC MainPad melalui USB...",
            "Searching for MainPad PC over USB..."
        )
        lifecycleScope.launch {
            val servers = try {
                client.discoverServers(extraTargets = listOf("127.0.0.1"))
            } catch (_: Exception) {
                emptyList()
            }
            usbConnectButton.isEnabled = true
            if (servers.isEmpty()) {
                statusText.text = AppStrings.t(
                    "PC tidak terdeteksi lewat USB. Pastikan USB Tethering aktif dan Firewall PC terbuka.",
                    "PC not found over USB. Ensure USB Tethering is on and PC Firewall is open."
                )
                return@launch
            }
            val target = servers.first()
            connectToServer(target.ipAddress, target.port)
        }
    }

    private fun updateUsbStatusUi(stickyIntent: Intent? = null) {
        val intent = stickyIntent ?: registerReceiver(
            null,
            IntentFilter("android.hardware.usb.action.USB_STATE")
        )
        val usbConnected = intent?.getBooleanExtra("connected", false) == true
        val rndisActive = intent?.getBooleanExtra("rndis", false) == true ||
            intent?.getBooleanExtra("ncm", false) == true ||
            hasActiveUsbNetworkInterface()

        when {
            rndisActive -> {
                usbStatusText.text = AppStrings.t(
                    "● Kabel USB & USB Tethering terhubung",
                    "● USB Cable & USB Tethering connected"
                )
                usbStatusText.setTextColor(Color.parseColor("#34D399"))
            }
            usbConnected -> {
                usbStatusText.text = AppStrings.t(
                    "● Kabel USB terhubung (aktifkan USB Tethering di Pengaturan HP)",
                    "● USB Cable connected (enable USB Tethering in Phone Settings)"
                )
                usbStatusText.setTextColor(Color.parseColor("#FBBF24"))
            }
            else -> {
                usbStatusText.text = AppStrings.t(
                    "● Kabel USB belum terhubung",
                    "● USB Cable not connected"
                )
                usbStatusText.setTextColor(Color.parseColor("#F87171"))
            }
        }
    }

    private fun hasActiveUsbNetworkInterface(): Boolean {
        return try {
            val interfaces = NetworkInterface.getNetworkInterfaces() ?: return false
            for (ni in interfaces) {
                if (!ni.isUp || ni.isLoopback) continue
                val name = ni.name.lowercase()
                if (name.startsWith("rndis") || name.startsWith("usb") || name.startsWith("ncm")) {
                    if (ni.inetAddresses.hasMoreElements()) {
                        return true
                    }
                }
            }
            false
        } catch (_: Exception) {
            false
        }
    }

    private fun showSettingsDialog() {
        val container = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(56, 24, 56, 8)
        }

        val group = android.widget.RadioGroup(this)
        val rbId = RadioButton(this).apply { text = "Bahasa Indonesia" }
        val rbEn = RadioButton(this).apply { text = "English" }
        group.addView(rbId)
        group.addView(rbEn)
        group.check(if (AppStrings.currentLang == "en") rbEn.id else rbId.id)
        container.addView(group)

        val dialog = AlertDialog.Builder(this)
            .setTitle(AppStrings.t("Pengaturan", "Settings"))
            .setView(container)
            .setPositiveButton(AppStrings.t("Simpan", "Save")) { _, _ ->
                AppStrings.setLanguage(this, if (rbEn.isChecked) "en" else "id")
                applyLanguage()
            }
            .setNeutralButton(AppStrings.t("Tentang", "About")) { _, _ ->
                showAboutDialog()
            }
            .setNegativeButton(AppStrings.t("Batal", "Cancel"), null)
            .create()

        val licenseBtn = Button(this).apply {
            text = AppStrings.t("Lisensi (MIT License)", "License (MIT License)")
            setOnClickListener {
                dialog.dismiss()
                showLicenseDialog()
            }
        }
        container.addView(licenseBtn)
        dialog.show()
    }

    private fun showLicenseDialog() {
        AlertDialog.Builder(this)
            .setTitle(AppStrings.t("Lisensi MIT (MIT License)", "MIT License"))
            .setMessage(
                AppStrings.t(
                    "Apa artinya?\nMainPad gratis digunakan, dimodifikasi, dan dibagikan oleh siapa saja (termasuk komersial), selama menyertakan hak cipta (Copyright 2026 Flex Bro) dan digunakan apa adanya tanpa garansi.\n\n",
                    "What does it mean?\nMainPad is free to use, modify, and share by anyone (including commercially), as long as the copyright notice (Copyright 2026 Flex Bro) is preserved and provided as-is without warranty.\n\n"
                ) +
                    "MIT License\n\nCopyright (c) 2026 Flex Bro\n\n" +
                    "Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:\n\n" +
                    "The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.\n\n" +
                    "THE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT."
            )
            .setPositiveButton(AppStrings.t("Tutup", "Close"), null)
            .show()
    }

    private fun showAboutDialog() {
        AlertDialog.Builder(this)
            .setIcon(R.mipmap.ic_launcher)
            .setTitle("MainPad v1.0.1")
            .setMessage(
                AppStrings.t(
                    "by Flex Bro\n\n" +
                        "Jadikan HP Android sebagai Virtual Xbox 360 Controller di Windows melalui Wi-Fi (UDP) atau USB.\n\n" +
                        "• Multi-Touch Xbox Layout\n" +
                        "• Drag & Drop Custom Layout\n" +
                        "• Rumble / Force Feedback\n" +
                        "• Auto-Discovery PC (:39515 / :39516)",
                    "by Flex Bro\n\n" +
                        "Turn your Android phone into a Virtual Xbox 360 Controller on Windows over Wi-Fi (UDP) or USB.\n\n" +
                        "• Multi-Touch Xbox Layout\n" +
                        "• Drag & Drop Custom Layout\n" +
                        "• Rumble / Force Feedback\n" +
                        "• Auto-Discovery PC (:39515 / :39516)"
                )
            )
            .setPositiveButton(AppStrings.t("Tutup", "Close"), null)
            .show()
    }

    private fun readBatteryPercent(): Byte {
        val bm = getSystemService(Context.BATTERY_SERVICE) as? BatteryManager
        val pct = bm?.getIntProperty(BatteryManager.BATTERY_PROPERTY_CAPACITY) ?: -1
        return if (pct in 0..100) pct.toByte() else 255.toByte()
    }

    private fun triggerRumble(largeMotor: Int, smallMotor: Int) {
        try {
            val intensity = maxOf(largeMotor, smallMotor).coerceIn(0, 255)

            val vibrator = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
                val vm = getSystemService(Context.VIBRATOR_MANAGER_SERVICE) as? VibratorManager
                vm?.defaultVibrator
            } else {
                @Suppress("DEPRECATION")
                getSystemService(Context.VIBRATOR_SERVICE) as? Vibrator
            } ?: return

            if (!vibrator.hasVibrator()) return

            if (intensity == 0) {
                vibrator.cancel()
                return
            }

            val amplitude = if (vibrator.hasAmplitudeControl()) {
                intensity.coerceIn(1, 255)
            } else {
                VibrationEffect.DEFAULT_AMPLITUDE
            }
            vibrator.vibrate(VibrationEffect.createOneShot(1500L, amplitude))
        } catch (_: Exception) {
            // Never let vibration errors interrupt gameplay or UDP connection.
        }
    }
}
