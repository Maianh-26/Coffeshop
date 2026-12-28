package com.coffeeshop.coffee_app

import android.content.Context
import android.text.Selection
import android.view.KeyEvent
import android.view.View
import android.view.inputmethod.BaseInputConnection
import android.view.inputmethod.EditorInfo
import android.widget.FrameLayout
import io.flutter.embedding.android.FlutterActivity
import io.flutter.embedding.android.FlutterView

class MainActivity : FlutterActivity() {
    override fun setContentView(view: View) = super.setContentView(KhungNhanPhimXoa(this).apply { addView(view) })
}

/**
 * Sửa lỗi gõ tiếng Việt bằng bộ gõ trên máy tính (UniKey gõ vào máy ảo). Bộ gõ đổi "a" thành "à" bằng phím xóa
 * rồi chèn chữ mới; Flutter xử lý phím xóa ở phía Dart nên chậm hơn chữ mới chèn thẳng vào ô nhập, chữ bị thừa,
 * mất, đảo chỗ. Khung này nhận phím xóa trước cả bàn phím ảo và xóa ngay trong ô nhập, như ô nhập có sẵn của Android.
 */
private class KhungNhanPhimXoa(context: Context) : FrameLayout(context) {
    private var lanXoaTruoc = 0L
    private var viTriXoa = 0
    private var dangGiuPhim = false

    override fun dispatchKeyEventPreIme(event: KeyEvent): Boolean {
        if (event.keyCode == KeyEvent.KEYCODE_DEL) {
            if (event.action == KeyEvent.ACTION_DOWN) {
                dangGiuPhim = event.hasNoModifiers() && xoaChuTruoc(event.eventTime)
                if (dangGiuPhim) return true
            } else if (dangGiuPhim) {
                dangGiuPhim = false
                return true
            }
        }
        return super.dispatchKeyEventPreIme(event)
    }

    /** Trả false khi không có ô nhập nào đang mở, hoặc bàn phím đang soạn dở chữ: để Flutter xử lý như thường */
    private fun xoaChuTruoc(luc: Long): Boolean {
        val oNhap = (findFocus() as? FlutterView)?.onCreateInputConnection(EditorInfo()) as? BaseInputConnection
        val chu = oNhap?.editable ?: return false
        val soanTu = BaseInputConnection.getComposingSpanStart(chu)
        val soanDen = BaseInputConnection.getComposingSpanEnd(chu)
        val dau = Selection.getSelectionStart(chu)
        val cuoi = Selection.getSelectionEnd(chu)
        oNhap.closeConnection()
        if (soanTu >= 0) {
            // Đóng kết nối làm mất phần đang soạn của bàn phím -> đặt lại
            oNhap.setComposingRegion(soanTu, soanDen)
            return false
        }
        if (dau < 0) return false

        // Các phím xóa liền nhau của bộ gõ: chữ mới có thể đã chèn xen giữa -> xóa tiếp từ chỗ cũ, không từ con trỏ
        val cungCum = luc - lanXoaTruoc <= CUM_PHIM_MS
        lanXoaTruoc = luc
        if (!cungCum && dau != cuoi) {
            viTriXoa = minOf(dau, cuoi)
            chu.delete(viTriXoa, maxOf(dau, cuoi))
            return true
        }
        val den = if (cungCum) minOf(viTriXoa, chu.length) else cuoi
        viTriXoa = if (den > 0) den - Character.charCount(Character.codePointBefore(chu, den)) else 0
        chu.delete(viTriXoa, den)
        return true
    }

    private companion object {
        /** Bộ gõ gửi các phím xóa cách nhau vài ms; người bấm hoặc giữ phím thì chậm hơn nhiều */
        const val CUM_PHIM_MS = 15L
    }
}
