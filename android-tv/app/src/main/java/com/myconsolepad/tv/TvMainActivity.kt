package com.myconsolepad.tv

import android.content.Intent
import android.graphics.Color
import android.os.Bundle
import android.provider.Settings
import android.widget.Button
import android.widget.LinearLayout
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import com.myconsolepad.tv.network.ConnectedPhone
import com.myconsolepad.tv.network.UdpReceiverServer
import com.myconsolepad.tv.service.MainPadAccessibilityService
import java.net.Inet4Address
import java.net.NetworkInterface

class TvMainActivity : AppCompatActivity() {

    private lateinit var tvIpText: TextView
    private lateinit var serviceStatusText: TextView
    private lateinit var devicesContainer: LinearLayout
    private lateinit var accessibilityButton: Button

    private lateinit var server: UdpReceiverServer

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContentView(R.layout.activity_tv_main)

        tvIpText = findViewById(R.id.tvIpText)
        serviceStatusText = findViewById(R.id.serviceStatusText)
        devicesContainer = findViewById(R.id.devicesContainer)
        accessibilityButton = findViewById(R.id.accessibilityButton)

        val ips = getLocalIpv4Addresses().joinToString(" | ")
        tvIpText.text = "IP TV: $ips  •  UDP :39515  •  Discovery :39516"

        accessibilityButton.setOnClickListener {
            startActivity(Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS))
        }

        server = UdpReceiverServer { devices ->
            runOnUiThread { renderDevices(devices) }
        }
        server.start()
        renderDevices(emptyList())
    }

    override fun onResume() {
        super.onResume()
        updateAccessibilityStatus()
    }

    override fun onDestroy() {
        super.onDestroy()
        server.stop()
    }

    private fun updateAccessibilityStatus() {
        val active = MainPadAccessibilityService.instance != null
        if (active) {
            serviceStatusText.text = "Aksesibilitas Aktif — HP bisa mengendalikan navigasi Android TV (A=OK, B=Back, Xbox=Home, D-Pad=Geser)."
            serviceStatusText.setTextColor(Color.parseColor("#34D399"))
        } else {
            serviceStatusText.text = "Aksesibilitas Belum Aktif — Klik 'Aktifkan Aksesibilitas' lalu nyalakan 'MainPad TV Input Service'."
            serviceStatusText.setTextColor(Color.parseColor("#FBBF24"))
        }
    }

    private fun renderDevices(devices: List<ConnectedPhone>) {
        devicesContainer.removeAllViews()
        if (devices.isEmpty()) {
            val empty = TextView(this).apply {
                text = "Belum ada HP terhubung.\nBuka MainPad di HP Android pada Wi-Fi yang sama dan ketuk Cari PC Otomatis."
                setTextColor(Color.parseColor("#9CA3AF"))
                textSize = 15f
            }
            devicesContainer.addView(empty)
            return
        }

        for (device in devices) {
            val row = LinearLayout(this).apply {
                orientation = LinearLayout.HORIZONTAL
                setPadding(8, 12, 8, 12)
            }
            val info = TextView(this).apply {
                layoutParams = LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f)
                text = "Player ${device.playerSlot}  •  ${device.deviceName}  •  ${device.address.address.hostAddress}  •  Baterai ${device.batteryPercent}%  •  Input ${device.lastInputSummary}"
                setTextColor(Color.parseColor("#F9FAFB"))
                textSize = 15f
            }
            val disconnectBtn = Button(this).apply {
                text = "Putuskan"
                isFocusable = true
                setOnClickListener { server.disconnectSlot(device.playerSlot) }
            }
            row.addView(info)
            row.addView(disconnectBtn)
            devicesContainer.addView(row)
        }
    }

    private fun getLocalIpv4Addresses(): List<String> {
        val result = mutableListOf<String>()
        try {
            val interfaces = NetworkInterface.getNetworkInterfaces() ?: return listOf("127.0.0.1")
            for (ni in interfaces) {
                if (!ni.isUp || ni.isLoopback) continue
                for (addr in ni.inetAddresses) {
                    if (addr is Inet4Address && !addr.isLoopbackAddress) {
                        addr.hostAddress?.let { result.add(it) }
                    }
                }
            }
        } catch (_: Exception) {
            // Fallback below.
        }
        return if (result.isEmpty()) listOf("127.0.0.1") else result.distinct()
    }
}
