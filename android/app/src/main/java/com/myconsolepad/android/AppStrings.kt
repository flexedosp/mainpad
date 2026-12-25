package com.myconsolepad.android

import android.content.Context

object AppStrings {
    private const val PREFS_NAME = "myconsolepad_settings"
    private const val KEY_LANG = "lang"

    var currentLang: String = "id"
        private set

    fun init(context: Context) {
        val prefs = context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
        currentLang = if (prefs.getString(KEY_LANG, "id") == "en") "en" else "id"
    }

    fun setLanguage(context: Context, lang: String) {
        currentLang = if (lang == "en") "en" else "id"
        context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE)
            .edit()
            .putString(KEY_LANG, currentLang)
            .apply()
    }

    fun t(idText: String, enText: String): String =
        if (currentLang == "en") enText else idText
}
