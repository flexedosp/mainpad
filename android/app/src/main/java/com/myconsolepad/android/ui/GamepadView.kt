package com.myconsolepad.android.ui

import android.content.Context
import android.graphics.Canvas
import android.graphics.Color
import android.graphics.DashPathEffect
import android.graphics.Paint
import android.graphics.RectF
import android.util.AttributeSet
import android.view.HapticFeedbackConstants
import android.view.MotionEvent
import android.view.ScaleGestureDetector
import android.view.View
import com.myconsolepad.android.protocol.GamepadState
import com.myconsolepad.android.protocol.XboxButtonMask
import kotlin.math.hypot
import kotlin.math.min

class GamepadView @JvmOverloads constructor(
    context: Context,
    attrs: AttributeSet? = null
) : View(context, attrs) {

    var onStateChanged: ((GamepadState) -> Unit)? = null
    var onEditSelectionChanged: ((label: String?, scalePercent: Int?) -> Unit)? = null

    var isEditMode: Boolean = false
        set(value) {
            field = value
            activeDragGroup = null
            selectedGroup = null
            pointerButtons.clear()
            leftStick.pointerId = -1
            rightStick.pointerId = -1
            emitStateIfChanged()
            onEditSelectionChanged?.invoke(null, null)
            invalidate()
        }

    private enum class ControlGroup(val key: String, val displayName: String) {
        LEFT_STICK("left_stick", "Analog L"),
        RIGHT_STICK("right_stick", "Analog R"),
        DPAD("dpad", "D-Pad"),
        ABXY("abxy", "ABXY"),
        LT("lt", "LT"),
        LB("lb", "LB"),
        RB("rb", "RB"),
        RT("rt", "RT"),
        MENU("menu", "Menu")
    }

    private data class RectButton(
        val label: String,
        val mask: Int,
        val group: ControlGroup,
        val rect: RectF = RectF(),
        val isLeftTrigger: Boolean = false,
        val isRightTrigger: Boolean = false
    )

    private data class CircleButton(
        val label: String,
        val mask: Int,
        val color: Int,
        var cx: Float = 0f,
        var cy: Float = 0f,
        var radius: Float = 0f
    )

    private data class StickControl(
        var cx: Float = 0f,
        var cy: Float = 0f,
        var baseRadius: Float = 0f,
        var knobX: Float = 0f,
        var knobY: Float = 0f,
        var pointerId: Int = -1
    )

    private val prefs = context.getSharedPreferences("myconsolepad_layout", Context.MODE_PRIVATE)
    private val groupCenters = mutableMapOf<ControlGroup, Pair<Float, Float>>()
    private val groupScales = mutableMapOf<ControlGroup, Float>()

    private val leftStick = StickControl()
    private val rightStick = StickControl()

    private val shoulderButtons = listOf(
        RectButton("LT", 0, ControlGroup.LT, isLeftTrigger = true),
        RectButton("LB", XboxButtonMask.LEFT_SHOULDER, ControlGroup.LB),
        RectButton("RB", XboxButtonMask.RIGHT_SHOULDER, ControlGroup.RB),
        RectButton("RT", 0, ControlGroup.RT, isRightTrigger = true)
    )

    private val menuButtons = listOf(
        RectButton("BACK", XboxButtonMask.BACK, ControlGroup.MENU),
        RectButton("XBOX", XboxButtonMask.GUIDE, ControlGroup.MENU),
        RectButton("START", XboxButtonMask.START, ControlGroup.MENU)
    )

    private val dpadButtons = listOf(
        RectButton("▲", XboxButtonMask.DPAD_UP, ControlGroup.DPAD),
        RectButton("▼", XboxButtonMask.DPAD_DOWN, ControlGroup.DPAD),
        RectButton("◀", XboxButtonMask.DPAD_LEFT, ControlGroup.DPAD),
        RectButton("▶", XboxButtonMask.DPAD_RIGHT, ControlGroup.DPAD)
    )

    private val faceButtons = listOf(
        CircleButton("A", XboxButtonMask.A, Color.parseColor("#22C55E")),
        CircleButton("B", XboxButtonMask.B, Color.parseColor("#EF4444")),
        CircleButton("X", XboxButtonMask.X, Color.parseColor("#3B82F6")),
        CircleButton("Y", XboxButtonMask.Y, Color.parseColor("#EAB308"))
    )

    private val pointerButtons = mutableMapOf<Int, Any>()
    private var lastState = GamepadState()
    private var activeDragGroup: ControlGroup? = null
    private var selectedGroup: ControlGroup? = null
    private var lastDragX = 0f
    private var lastDragY = 0f
    private var unitSize = 60f

    private val scaleDetector = ScaleGestureDetector(
        context,
        object : ScaleGestureDetector.SimpleOnScaleGestureListener() {
            override fun onScaleBegin(detector: ScaleGestureDetector): Boolean {
                if (selectedGroup == null) {
                    selectedGroup = findGroupAt(detector.focusX, detector.focusY)
                }
                return selectedGroup != null
            }

            override fun onScale(detector: ScaleGestureDetector): Boolean {
                val group = selectedGroup ?: return false
                val current = scaleOf(group)
                val updated = (current * detector.scaleFactor).coerceIn(0.6f, 1.8f)
                groupScales[group] = updated
                applyGroupPositions()
                onEditSelectionChanged?.invoke(group.displayName, (updated * 100).toInt())
                invalidate()
                return true
            }
        }
    )

    private val bgPaint = Paint().apply { color = Color.parseColor("#0B0F17") }
    private val baseCirclePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#161E2E")
        style = Paint.Style.FILL
    }
    private val strokePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#293548")
        style = Paint.Style.STROKE
        strokeWidth = 3f
    }
    private val editStrokePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#F59E0B")
        style = Paint.Style.STROKE
        strokeWidth = 3f
        pathEffect = DashPathEffect(floatArrayOf(14f, 10f), 0f)
    }
    private val selectedEditStrokePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#38BDF8")
        style = Paint.Style.STROKE
        strokeWidth = 5f
        pathEffect = DashPathEffect(floatArrayOf(14f, 8f), 0f)
    }
    private val knobPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#3B82F6")
        style = Paint.Style.FILL
    }
    private val btnFillPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#1A2333")
        style = Paint.Style.FILL
    }
    private val btnActivePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#2563EB")
        style = Paint.Style.FILL
    }
    private val textPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        color = Color.parseColor("#F3F4F6")
        textAlign = Paint.Align.CENTER
        isFakeBoldText = true
    }

    override fun onSizeChanged(w: Int, h: Int, oldw: Int, oldh: Int) {
        super.onSizeChanged(w, h, oldw, oldh)
        if (w <= 0 || h <= 0) return
        unitSize = min(w / 16f, h / 9f)
        loadLayoutOrDefaults(w.toFloat(), h.toFloat())
        applyGroupPositions()
    }

    fun adjustSelectedScale(delta: Float) {
        val group = selectedGroup ?: return
        val current = groupScales[group] ?: 1.0f
        val updated = (current + delta).coerceIn(0.6f, 1.8f)
        groupScales[group] = updated
        applyGroupPositions()
        onEditSelectionChanged?.invoke(group.displayName, (updated * 100).toInt())
        invalidate()
    }

    fun saveLayout() {
        if (width <= 0 || height <= 0) return
        val editor = prefs.edit()
        for ((group, center) in groupCenters) {
            editor.putFloat("${group.key}_x", center.first / width)
            editor.putFloat("${group.key}_y", center.second / height)
            editor.putFloat("${group.key}_scale", groupScales[group] ?: 1.0f)
        }
        editor.apply()
    }

    fun resetLayout() {
        prefs.edit().clear().apply()
        if (width > 0 && height > 0) {
            loadDefaultCenters(width.toFloat(), height.toFloat())
            applyGroupPositions()
            selectedGroup?.let {
                onEditSelectionChanged?.invoke(it.displayName, 100)
            }
            invalidate()
        }
    }

    private fun loadLayoutOrDefaults(wf: Float, hf: Float) {
        loadDefaultCenters(wf, hf)
        for (group in ControlGroup.entries) {
            val rx = prefs.getFloat("${group.key}_x", -1f)
            val ry = prefs.getFloat("${group.key}_y", -1f)
            if (rx in 0f..1f && ry in 0f..1f) {
                groupCenters[group] = (rx * wf) to (ry * hf)
            }
            val scale = prefs.getFloat("${group.key}_scale", 1.0f)
            groupScales[group] = scale.coerceIn(0.6f, 1.8f)
        }
    }

    private fun loadDefaultCenters(wf: Float, hf: Float) {
        val u = unitSize
        val topCenterY = u * 0.875f
        val barW = u * 2.1f

        groupCenters[ControlGroup.LT] = (u * 0.5f + barW / 2f) to topCenterY
        groupCenters[ControlGroup.LB] = (u * 2.8f + barW / 2f) to topCenterY
        groupCenters[ControlGroup.RB] = (wf - u * 4.9f + barW / 2f) to topCenterY
        groupCenters[ControlGroup.RT] = (wf - u * 2.6f + barW / 2f) to topCenterY
        groupCenters[ControlGroup.MENU] = (wf / 2f) to (u * 2.275f)
        groupCenters[ControlGroup.LEFT_STICK] = (u * 2.8f) to (hf * 0.45f)
        groupCenters[ControlGroup.DPAD] = (u * 5.6f) to (hf * 0.68f)
        groupCenters[ControlGroup.ABXY] = (wf - u * 2.8f) to (hf * 0.45f)
        groupCenters[ControlGroup.RIGHT_STICK] = (wf - u * 5.6f) to (hf * 0.68f)

        for (group in ControlGroup.entries) {
            groupScales[group] = 1.0f
        }
    }

    private fun scaleOf(group: ControlGroup): Float = groupScales[group] ?: 1.0f

    private fun applyGroupPositions() {
        val u = unitSize

        val ltScale = scaleOf(ControlGroup.LT)
        setRectCenter(shoulderButtons[0].rect, groupCenters[ControlGroup.LT]!!, u * 2.1f * ltScale, u * 1.05f * ltScale)

        val lbScale = scaleOf(ControlGroup.LB)
        setRectCenter(shoulderButtons[1].rect, groupCenters[ControlGroup.LB]!!, u * 2.1f * lbScale, u * 1.05f * lbScale)

        val rbScale = scaleOf(ControlGroup.RB)
        setRectCenter(shoulderButtons[2].rect, groupCenters[ControlGroup.RB]!!, u * 2.1f * rbScale, u * 1.05f * rbScale)

        val rtScale = scaleOf(ControlGroup.RT)
        setRectCenter(shoulderButtons[3].rect, groupCenters[ControlGroup.RT]!!, u * 2.1f * rtScale, u * 1.05f * rtScale)

        val menuScale = scaleOf(ControlGroup.MENU)
        val (menuCx, menuCy) = groupCenters[ControlGroup.MENU]!!
        val menuW = u * 1.55f * menuScale
        val menuH = u * 0.85f * menuScale
        menuButtons[0].rect.set(menuCx - menuW * 1.8f, menuCy - menuH / 2f, menuCx - menuW * 0.8f, menuCy + menuH / 2f)
        menuButtons[1].rect.set(menuCx - menuW * 0.5f, menuCy - menuH / 2f - u * 0.1f * menuScale, menuCx + menuW * 0.5f, menuCy + menuH / 2f + u * 0.1f * menuScale)
        menuButtons[2].rect.set(menuCx + menuW * 0.8f, menuCy - menuH / 2f, menuCx + menuW * 1.8f, menuCy + menuH / 2f)

        val lsScale = scaleOf(ControlGroup.LEFT_STICK)
        val (lsX, lsY) = groupCenters[ControlGroup.LEFT_STICK]!!
        leftStick.cx = lsX
        leftStick.cy = lsY
        leftStick.baseRadius = u * 1.75f * lsScale
        leftStick.knobX = lsX
        leftStick.knobY = lsY

        val dScale = scaleOf(ControlGroup.DPAD)
        val (dCx, dCy) = groupCenters[ControlGroup.DPAD]!!
        val dSize = u * 0.95f * dScale
        dpadButtons[0].rect.set(dCx - dSize / 2, dCy - dSize * 1.5f, dCx + dSize / 2, dCy - dSize / 2)
        dpadButtons[1].rect.set(dCx - dSize / 2, dCy + dSize / 2, dCx + dSize / 2, dCy + dSize * 1.5f)
        dpadButtons[2].rect.set(dCx - dSize * 1.5f, dCy - dSize / 2, dCx - dSize / 2, dCy + dSize / 2)
        dpadButtons[3].rect.set(dCx + dSize / 2, dCy - dSize / 2, dCx + dSize * 1.5f, dCy + dSize / 2)

        val abxyScale = scaleOf(ControlGroup.ABXY)
        val (fCx, fCy) = groupCenters[ControlGroup.ABXY]!!
        val fSpread = u * 1.35f * abxyScale
        val fRadius = u * 0.72f * abxyScale
        faceButtons[0].apply { cx = fCx; cy = fCy + fSpread; radius = fRadius }
        faceButtons[1].apply { cx = fCx + fSpread; cy = fCy; radius = fRadius }
        faceButtons[2].apply { cx = fCx - fSpread; cy = fCy; radius = fRadius }
        faceButtons[3].apply { cx = fCx; cy = fCy - fSpread; radius = fRadius }

        val rsScale = scaleOf(ControlGroup.RIGHT_STICK)
        val (rsX, rsY) = groupCenters[ControlGroup.RIGHT_STICK]!!
        rightStick.cx = rsX
        rightStick.cy = rsY
        rightStick.baseRadius = u * 1.6f * rsScale
        rightStick.knobX = rsX
        rightStick.knobY = rsY
    }

    private fun setRectCenter(rect: RectF, center: Pair<Float, Float>, w: Float, h: Float) {
        rect.set(center.first - w / 2f, center.second - h / 2f, center.first + w / 2f, center.second + h / 2f)
    }

    override fun onDraw(canvas: Canvas) {
        canvas.drawRect(0f, 0f, width.toFloat(), height.toFloat(), bgPaint)

        val allRects = shoulderButtons + menuButtons + dpadButtons
        for (btn in allRects) {
            val active = !isEditMode && pointerButtons.containsValue(btn)
            val paint = if (active) btnActivePaint else btnFillPaint
            val rectStroke = when {
                !isEditMode -> strokePaint
                selectedGroup == btn.group -> selectedEditStrokePaint
                else -> editStrokePaint
            }
            canvas.drawRoundRect(btn.rect, 18f, 18f, paint)
            canvas.drawRoundRect(btn.rect, 18f, 18f, rectStroke)
            textPaint.textSize = unitSize * 0.46f * scaleOf(btn.group)
            val textY = btn.rect.centerY() - (textPaint.descent() + textPaint.ascent()) / 2f
            canvas.drawText(btn.label, btn.rect.centerX(), textY, textPaint)
        }

        val abxyScale = scaleOf(ControlGroup.ABXY)
        textPaint.textSize = unitSize * 0.48f * abxyScale
        for (btn in faceButtons) {
            val active = !isEditMode && pointerButtons.containsValue(btn)
            val fill = Paint(Paint.ANTI_ALIAS_FLAG).apply {
                color = if (active) btn.color else Color.parseColor("#1A2333")
            }
            val border = Paint(Paint.ANTI_ALIAS_FLAG).apply {
                color = when {
                    !isEditMode -> btn.color
                    selectedGroup == ControlGroup.ABXY -> Color.parseColor("#38BDF8")
                    else -> Color.parseColor("#F59E0B")
                }
                style = Paint.Style.STROKE
                strokeWidth = if (isEditMode && selectedGroup == ControlGroup.ABXY) 5f else 4f
                if (isEditMode) pathEffect = DashPathEffect(floatArrayOf(12f, 8f), 0f)
            }
            canvas.drawCircle(btn.cx, btn.cy, btn.radius, fill)
            canvas.drawCircle(btn.cx, btn.cy, btn.radius, border)
            val textY = btn.cy - (textPaint.descent() + textPaint.ascent()) / 2f
            canvas.drawText(btn.label, btn.cx, textY, textPaint)
        }

        drawStick(canvas, leftStick, "L", ControlGroup.LEFT_STICK)
        drawStick(canvas, rightStick, "R", ControlGroup.RIGHT_STICK)
    }

    private fun drawStick(canvas: Canvas, stick: StickControl, label: String, group: ControlGroup) {
        val borderPaint = when {
            !isEditMode -> strokePaint
            selectedGroup == group -> selectedEditStrokePaint
            else -> editStrokePaint
        }
        canvas.drawCircle(stick.cx, stick.cy, stick.baseRadius, baseCirclePaint)
        canvas.drawCircle(stick.cx, stick.cy, stick.baseRadius, borderPaint)
        val knobRadius = stick.baseRadius * 0.44f
        canvas.drawCircle(stick.knobX, stick.knobY, knobRadius, knobPaint)
        textPaint.textSize = unitSize * 0.48f * scaleOf(group)
        val textY = stick.knobY - (textPaint.descent() + textPaint.ascent()) / 2f
        canvas.drawText(label, stick.knobX, textY, textPaint)
    }

    override fun onTouchEvent(event: MotionEvent): Boolean {
        if (isEditMode) {
            return handleEditTouch(event)
        }

        val action = event.actionMasked
        val index = event.actionIndex
        val pointerId = event.getPointerId(index)

        when (action) {
            MotionEvent.ACTION_DOWN, MotionEvent.ACTION_POINTER_DOWN -> {
                handlePointerDown(pointerId, event.getX(index), event.getY(index))
            }
            MotionEvent.ACTION_MOVE -> {
                for (i in 0 until event.pointerCount) {
                    val id = event.getPointerId(i)
                    handlePointerMove(id, event.getX(i), event.getY(i))
                }
            }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_POINTER_UP, MotionEvent.ACTION_CANCEL -> {
                handlePointerUp(pointerId)
            }
        }

        emitStateIfChanged()
        invalidate()
        return true
    }

    private fun handleEditTouch(event: MotionEvent): Boolean {
        scaleDetector.onTouchEvent(event)
        if (scaleDetector.isInProgress) {
            activeDragGroup = null
            return true
        }

        val x = event.x
        val y = event.y
        when (event.actionMasked) {
            MotionEvent.ACTION_DOWN -> {
                activeDragGroup = findGroupAt(x, y)
                if (activeDragGroup != null) {
                    selectedGroup = activeDragGroup
                    val pct = (scaleOf(activeDragGroup!!) * 100).toInt()
                    onEditSelectionChanged?.invoke(activeDragGroup!!.displayName, pct)
                    invalidate()
                }
                lastDragX = x
                lastDragY = y
            }
            MotionEvent.ACTION_MOVE -> {
                if (event.pointerCount > 1) return true
                val group = activeDragGroup ?: return true
                val dx = x - lastDragX
                val dy = y - lastDragY
                lastDragX = x
                lastDragY = y

                val current = groupCenters[group] ?: return true
                val margin = unitSize * 0.6f
                val nx = (current.first + dx).coerceIn(margin, width - margin)
                val ny = (current.second + dy).coerceIn(margin, height - margin)
                groupCenters[group] = nx to ny
                applyGroupPositions()
                invalidate()
            }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_POINTER_UP, MotionEvent.ACTION_CANCEL -> {
                activeDragGroup = null
            }
        }
        return true
    }

    private fun findGroupAt(x: Float, y: Float): ControlGroup? {
        if (hypot(x - leftStick.cx, y - leftStick.cy) <= leftStick.baseRadius * 1.15f) return ControlGroup.LEFT_STICK
        if (hypot(x - rightStick.cx, y - rightStick.cy) <= rightStick.baseRadius * 1.15f) return ControlGroup.RIGHT_STICK
        if (faceButtons.any { hypot(x - it.cx, y - it.cy) <= it.radius * 1.4f }) return ControlGroup.ABXY
        if (dpadButtons.any { it.rect.contains(x, y) }) return ControlGroup.DPAD
        if (shoulderButtons[0].rect.contains(x, y)) return ControlGroup.LT
        if (shoulderButtons[1].rect.contains(x, y)) return ControlGroup.LB
        if (shoulderButtons[2].rect.contains(x, y)) return ControlGroup.RB
        if (shoulderButtons[3].rect.contains(x, y)) return ControlGroup.RT
        if (menuButtons.any { it.rect.contains(x, y) }) return ControlGroup.MENU
        return null
    }

    private fun handlePointerDown(pointerId: Int, x: Float, y: Float) {
        if (leftStick.pointerId == -1 && hypot(x - leftStick.cx, y - leftStick.cy) <= leftStick.baseRadius * 1.15f) {
            leftStick.pointerId = pointerId
            updateStickPosition(leftStick, x, y)
            performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP)
            return
        }
        if (rightStick.pointerId == -1 && hypot(x - rightStick.cx, y - rightStick.cy) <= rightStick.baseRadius * 1.15f) {
            rightStick.pointerId = pointerId
            updateStickPosition(rightStick, x, y)
            performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP)
            return
        }

        val hitFace = faceButtons.firstOrNull { hypot(x - it.cx, y - it.cy) <= it.radius * 1.15f }
        if (hitFace != null) {
            pointerButtons[pointerId] = hitFace
            performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP)
            return
        }

        val allRects = shoulderButtons + menuButtons + dpadButtons
        val hitRect = allRects.firstOrNull { it.rect.contains(x, y) }
        if (hitRect != null) {
            pointerButtons[pointerId] = hitRect
            performHapticFeedback(HapticFeedbackConstants.KEYBOARD_TAP)
        }
    }

    private fun handlePointerMove(pointerId: Int, x: Float, y: Float) {
        if (leftStick.pointerId == pointerId) {
            updateStickPosition(leftStick, x, y)
        } else if (rightStick.pointerId == pointerId) {
            updateStickPosition(rightStick, x, y)
        }
    }

    private fun handlePointerUp(pointerId: Int) {
        pointerButtons.remove(pointerId)
        if (leftStick.pointerId == pointerId) {
            leftStick.pointerId = -1
            leftStick.knobX = leftStick.cx
            leftStick.knobY = leftStick.cy
        }
        if (rightStick.pointerId == pointerId) {
            rightStick.pointerId = -1
            rightStick.knobX = rightStick.cx
            rightStick.knobY = rightStick.cy
        }
    }

    private fun updateStickPosition(stick: StickControl, x: Float, y: Float) {
        val dx = x - stick.cx
        val dy = y - stick.cy
        val dist = hypot(dx, dy)
        val maxDist = stick.baseRadius * 0.72f
        if (dist > maxDist && dist > 0f) {
            stick.knobX = stick.cx + dx / dist * maxDist
            stick.knobY = stick.cy + dy / dist * maxDist
        } else {
            stick.knobX = x
            stick.knobY = y
        }
    }

    private fun emitStateIfChanged() {
        var mask = 0
        var lt = 0
        var rt = 0

        for (target in pointerButtons.values) {
            when (target) {
                is CircleButton -> mask = mask or target.mask
                is RectButton -> {
                    mask = mask or target.mask
                    if (target.isLeftTrigger) lt = 255
                    if (target.isRightTrigger) rt = 255
                }
            }
        }

        val (lx, ly) = stickToAxes(leftStick)
        val (rx, ry) = stickToAxes(rightStick)

        val current = GamepadState(
            buttons = mask,
            leftTrigger = lt,
            rightTrigger = rt,
            leftStickX = lx,
            leftStickY = ly,
            rightStickX = rx,
            rightStickY = ry
        )

        if (current != lastState) {
            lastState = current
            onStateChanged?.invoke(current)
        }
    }

    private fun stickToAxes(stick: StickControl): Pair<Short, Short> {
        val maxDist = stick.baseRadius * 0.72f
        if (maxDist <= 0f) return 0.toShort() to 0.toShort()

        val nx = ((stick.knobX - stick.cx) / maxDist).coerceIn(-1f, 1f)
        val ny = (-(stick.knobY - stick.cy) / maxDist).coerceIn(-1f, 1f)

        val sx = (nx * 32767f).toInt().coerceIn(-32768, 32767).toShort()
        val sy = (ny * 32767f).toInt().coerceIn(-32768, 32767).toShort()
        return sx to sy
    }
}
