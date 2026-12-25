package com.myconsolepad.tv.service

import android.accessibilityservice.AccessibilityService
import android.accessibilityservice.GestureDescription
import android.graphics.Path
import android.os.Handler
import android.os.Looper
import android.view.accessibility.AccessibilityEvent
import android.view.accessibility.AccessibilityNodeInfo
import com.myconsolepad.tv.protocol.InputPacket
import com.myconsolepad.tv.protocol.XboxButtonMask

class MainPadAccessibilityService : AccessibilityService() {

    companion object {
        @Volatile
        var instance: MainPadAccessibilityService? = null
            private set
    }

    private val mainHandler = Handler(Looper.getMainLooper())
    private var previousButtons = 0

    override fun onServiceConnected() {
        super.onServiceConnected()
        instance = this
    }

    override fun onAccessibilityEvent(event: AccessibilityEvent?) {
        // Not needed; actions are driven by incoming UDP packets.
    }

    override fun onInterrupt() {
        // Required override.
    }

    override fun onDestroy() {
        if (instance === this) {
            instance = null
        }
        super.onDestroy()
    }

    fun handleGamepadInput(input: InputPacket) {
        val newlyPressed = input.buttons and previousButtons.inv()
        previousButtons = input.buttons
        if (newlyPressed == 0) return

        mainHandler.post {
            if ((newlyPressed and XboxButtonMask.B) != 0) {
                performGlobalAction(GLOBAL_ACTION_BACK)
            }
            if ((newlyPressed and XboxButtonMask.GUIDE) != 0) {
                performGlobalAction(GLOBAL_ACTION_HOME)
            }
            if ((newlyPressed and XboxButtonMask.START) != 0) {
                performGlobalAction(GLOBAL_ACTION_RECENTS)
            }
            if ((newlyPressed and XboxButtonMask.A) != 0) {
                val focused = rootInActiveWindow?.findFocus(AccessibilityNodeInfo.FOCUS_INPUT)
                if (focused != null) {
                    focused.performAction(AccessibilityNodeInfo.ACTION_CLICK)
                } else {
                    tapCenter()
                }
            }
            if ((newlyPressed and XboxButtonMask.DPAD_UP) != 0) {
                swipeDirection(0f, 300f)
            }
            if ((newlyPressed and XboxButtonMask.DPAD_DOWN) != 0) {
                swipeDirection(0f, -300f)
            }
            if ((newlyPressed and XboxButtonMask.DPAD_LEFT) != 0) {
                swipeDirection(300f, 0f)
            }
            if ((newlyPressed and XboxButtonMask.DPAD_RIGHT) != 0) {
                swipeDirection(-300f, 0f)
            }
        }
    }

    private fun tapCenter() {
        val metrics = resources.displayMetrics
        val cx = metrics.widthPixels / 2f
        val cy = metrics.heightPixels / 2f
        val path = Path().apply { moveTo(cx, cy) }
        val stroke = GestureDescription.StrokeDescription(path, 0, 50)
        dispatchGesture(GestureDescription.Builder().addStroke(stroke).build(), null, null)
    }

    private fun swipeDirection(dx: Float, dy: Float) {
        val metrics = resources.displayMetrics
        val cx = metrics.widthPixels / 2f
        val cy = metrics.heightPixels / 2f
        val path = Path().apply {
            moveTo(cx, cy)
            lineTo(cx + dx, cy + dy)
        }
        val stroke = GestureDescription.StrokeDescription(path, 0, 120)
        dispatchGesture(GestureDescription.Builder().addStroke(stroke).build(), null, null)
    }
}
