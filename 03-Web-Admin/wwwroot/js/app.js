// CoffeeShop.Admin JavaScript Helper Utilities

window.appHelpers = {
    /**
     * Tải một file (ví dụ báo cáo Excel .xlsx) về máy người dùng.
     * @param {string} fileName Tên file
     * @param {Uint8Array} bytes Nội dung (Blazor gửi byte[] dưới dạng Uint8Array)
     * @param {string} mimeType Kiểu file
     */
    downloadFile: function (fileName, bytes, mimeType) {
        var blob = new Blob([bytes], { type: mimeType });
        var url = URL.createObjectURL(blob);
        var link = document.createElement("a");
        link.href = url;
        link.download = fileName;
        link.style.display = "none";
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        // Thu hồi sau một nhịp để trình duyệt kịp bắt đầu tải
        setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
    },

    /**
     * Dựng hóa đơn trong một iframe đúng khổ giấy. Có parent: iframe hiện trong phần tử đó (hộp xem hóa đơn ở trang
     * Đơn hàng — chủ quán 04/12/2026: bấm "In hóa đơn" chỉ hiện thiết kế + nội dung hóa đơn, không mở hộp thoại máy in).
     * Không có parent: iframe nằm ngoài màn hình (đo / kiểm thử bố cục).
     *
     * CHUẨN KHỔ GIẤY — giấy in nhiệt dạng cuộn của máy in hóa đơn:
     *  - K80 (mặc định): rộng 80mm, vùng in được 72mm (~48 ký tự/dòng font chuẩn). K58: rộng 58mm, vùng in 48mm.
     *  - Rộng cố định theo máy; DÀI không cố định (cuộn liên tục, in xong máy tự cắt) → đo chiều cao thật của
     *    hóa đơn rồi đặt @page đúng "rộng × cao" → mỗi hóa đơn là MỘT trang liền, đơn nhiều món thì dài ra.
     *    ("size: 80mm auto" là cú pháp không hợp lệ — trình duyệt bỏ qua cả dòng và in ra A4.)
     *
     * KHÔNG IN DỮ LIỆU THỪA: Chrome tự in header/footer (ngày giờ, tiêu đề trang, đường dẫn https) vào vùng LỀ trang.
     * Đặt @page margin: 0 thì không còn chỗ cho header/footer; lề thật của hóa đơn chuyển vào padding của <body>.
     * Tài liệu in cũng không có <title>.
     *
     * @param {string} selector CSS selector của phần tử chứa mẫu hóa đơn
     * @param {number} paperWidthMm 80 (K80) hoặc 58 (K58)
     * @param {HTMLElement} [parent] khung chứa để hiện hóa đơn
     * @returns {{frame: HTMLIFrameElement, paperWidthMm: number, contentWidthMm: number, heightMm: number}}
     */
    buildReceiptFrame: function (selector, paperWidthMm, parent) {
        var source = document.querySelector(selector);
        if (!source) throw new Error("Không tìm thấy mẫu hóa đơn: " + selector);

        var paper = paperWidthMm === 58 ? 58 : 80;
        var content = paper === 58 ? 48 : 72;       // vùng in được của máy in nhiệt
        var side = (paper - content) / 2;           // lề trái/phải → nội dung nằm giữa vùng in
        var top = 2, bottom = 8;                     // lề trên; lề dưới chừa chỗ cho dao cắt giấy
        var base = paper === 58 ? 11 : 12;           // cỡ chữ (px) — K58 hẹp hơn nên nhỏ hơn 1px
        // Cột số của bảng món (mm): SL | Đ.GIÁ | T.TIỀN; cột TÊN HÀNG lấy phần còn lại
        var colQty = paper === 58 ? 5 : 7, colPrice = paper === 58 ? 13 : 15, colTotal = paper === 58 ? 15 : 16;

        var css =
            "@page { margin: 0; }" +
            "* { box-sizing: border-box; }" +
            "html { margin: 0; padding: 0; }" +
            "body { margin: 0; width: " + paper + "mm; padding: " + top + "mm " + side + "mm " + bottom + "mm;" +
            " font: " + base + "px/1.5 Arial, 'Segoe UI', sans-serif; color: #000; overflow-wrap: anywhere;" +
            " -webkit-print-color-adjust: exact; print-color-adjust: exact; }" +
            ".r-center { text-align: center; }" +
            ".r-right { text-align: right; }" +
            ".r-head { margin-bottom: 8px; }" +
            ".r-shop { font-size: " + (base + 4) + "px; font-weight: 700; text-transform: uppercase; margin-bottom: 2px; }" +
            ".r-small { font-size: " + (base - 1) + "px; }" +
            ".r-title { font-size: " + (base + 3) + "px; font-weight: 700; margin-top: 6px; }" +
            "table { width: 100%; border-collapse: collapse; table-layout: fixed; }" +
            "td, th { padding: 1px 0; vertical-align: top; }" +
            ".r-info { margin: 2px 0 6px; }" +
            ".r-info td { padding-bottom: 2px; }" +
            (paper === 58 ? ".r-info td { white-space: normal; }" : ".r-info td { white-space: nowrap; }") +
            ".r-items .c-qty { width: " + colQty + "mm; }" +
            ".r-items .c-price { width: " + colPrice + "mm; }" +
            ".r-items .c-total { width: " + colTotal + "mm; }" +
            ".r-items thead th { text-align: left; font-weight: 700; border-top: 1px dashed #000; border-bottom: 1px dashed #000; padding: 3px 0; }" +
            // Tên hàng cách cột số một khoảng; SL căn giữa, tiền căn phải
            ".r-items td:first-child, .r-items th:first-child { padding-right: " + (paper === 58 ? 1 : 2) + "mm; }" +
            ".r-items .r-num { text-align: right; white-space: nowrap; font-variant-numeric: tabular-nums; padding-left: 2px; }" +
            ".r-items thead th.r-num { text-align: right; }" +
            ".r-items .r-num:nth-child(2) { text-align: center; padding-left: 0; }" +
            (paper === 58 ? ".r-items .r-num { font-size: " + (base - 1) + "px; }" : "") +
            ".r-line td { padding-top: 6px; }" +
            ".r-topping td { padding-top: 2px; }" +
            ".r-line, .r-topping, .r-note { break-inside: avoid; page-break-inside: avoid; }" +
            ".r-topping td:first-child { padding-left: 8px; }" +
            ".r-topping td { font-size: " + (base - 1) + "px; }" +
            ".r-note td { padding: 2px 0 2px 8px; font-style: italic; font-size: " + (base - 1) + "px; }" +
            ".r-sum td { font-weight: 700; border-top: 1px dashed #000; padding: 6px 0 4px; }" +
            ".r-row { display: flex; justify-content: space-between; align-items: baseline; gap: 8px; }" +
            ".r-money { white-space: nowrap; font-variant-numeric: tabular-nums; }" +
            ".r-total { font-size: " + (base + 4) + "px; font-weight: 700; margin-top: 6px; }" +
            ".r-words { font-style: italic; font-size: " + (base - 1) + "px; margin: 2px 0 6px; }" +
            ".r-paid { font-weight: 700; }" +
            ".r-thanks { margin-top: 10px; padding-top: 6px; border-top: 1px dashed #000; font-style: italic; }";

        var frame = document.createElement("iframe");
        frame.setAttribute("tabindex", "-1");
        if (parent) {
            // Hiện trong khung của trang (hộp xem hóa đơn): rộng đúng khổ giấy, cao theo nội dung (đặt bên dưới)
            frame.title = "Hóa đơn";
            frame.className = "receipt-frame";
            frame.style.width = paper + "mm";
            parent.replaceChildren(frame);
        } else {
            // Không có khung: iframe rộng đúng khổ giấy nhưng nằm ngoài màn hình (đo / kiểm thử bố cục)
            frame.setAttribute("aria-hidden", "true");
            frame.style.cssText = "position:fixed;left:-10000px;top:0;width:" + paper + "mm;height:10px;border:0;";
            document.body.appendChild(frame);
        }

        try {
            var doc = frame.contentWindow.document;
            doc.open();
            doc.write("<!doctype html><html lang='vi'><head><meta charset='utf-8'><title></title><style>" +
                css + "</style></head><body>" + source.innerHTML + "</body></html>");
            doc.close();

            // Chiều cao hóa đơn (đã gồm lề trong body): px CSS → mm (96px = 25,4mm), làm tròn lên để không mất dòng cuối
            var heightPx = Math.ceil(doc.body.getBoundingClientRect().height);
            var heightMm = Math.ceil(heightPx * 25.4 / 96);

            var page = doc.createElement("style");
            page.textContent = "@page { size: " + paper + "mm " + heightMm + "mm; margin: 0; }";
            doc.head.appendChild(page);
            if (parent) {
                // Hiện cả tờ, không thanh cuộn: cao theo toàn bộ tài liệu (gồm lề trong body)
                doc.documentElement.style.overflow = "hidden";
                frame.style.height = Math.max(heightPx, doc.documentElement.scrollHeight) + "px";
            }

            return { frame: frame, paperWidthMm: paper, contentWidthMm: content, heightMm: heightMm };
        } catch (e) {
            frame.remove();   // lỗi khi dựng hóa đơn → không để lại iframe ẩn
            throw e;
        }
    },

    /**
     * Cuộn tới phần tử khi màn hình hẹp (khung chi tiết nằm dưới danh sách thay vì bên cạnh).
     * @param {string} selector CSS selector của phần tử cần cuộn tới
     * @param {number} maxWidth Chỉ cuộn khi độ rộng cửa sổ nhỏ hơn hoặc bằng giá trị này (px)
     */
    scrollIntoViewOnNarrow: function (selector, maxWidth) {
        if (window.innerWidth > maxWidth) return;
        var el = document.querySelector(selector);
        if (!el) return;
        var reduce = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        el.scrollIntoView({ behavior: reduce ? "auto" : "smooth", block: "start" });
    },

    /**
     * Đưa focus về phần tử khi focus đã rơi ra ngoài nó (ví dụ nút vừa bấm bị khóa lúc đang lưu → focus về body).
     * Focus còn nằm trong phần tử (người dùng đang ở một ô nhập) thì giữ nguyên.
     * @param {HTMLElement} el Phần tử cần giữ focus bên trong
     */
    focusIfOutside: function (el) {
        if (el && !el.contains(document.activeElement)) el.focus();
    },

    /**
     * Escape trong hộp thoại khi đang mở lịch của ô chọn ngày (Radzen): chỉ đóng lịch, hộp thoại giữ nguyên.
     * @returns {boolean} true nếu vừa đóng một lịch đang mở
     */
    closeOpenPopup: function () {
        if (!window.Radzen || !Radzen.popups || Radzen.popups.length === 0) return false;
        Radzen.closeAllPopups();
        return true;
    },

    /**
     * Nhấn Escape khi đang gõ dở trong một ô: ô chưa phát sự kiện "change" nên Blazor chưa nhận giá trị vừa gõ.
     * Phát "change" cho ô đang focus (giữ nguyên focus) để form cập nhật trước khi hộp thoại quyết định có hỏi lại không.
     */
    commitActiveInput: function () {
        // Chỉ ô gõ chữ / số / ngày: ô chọn (select, checkbox, radio) đã phát "change" ngay khi chọn; ô chọn file
        // phát "change" thừa sẽ báo cho Blazor một danh sách file rỗng
        var a = document.activeElement;
        var skip = ['checkbox', 'radio', 'file', 'button', 'submit', 'reset', 'image', 'range', 'color'];
        if (a && (a.tagName === 'TEXTAREA' || (a.tagName === 'INPUT' && skip.indexOf(a.type) < 0))) {
            a.dispatchEvent(new Event('change', { bubbles: true }));
        }
    },

    /**
     * Đưa focus vào phần tử con đầu tiên khớp selector (bảng RadzenDataGrid: thẻ table là điểm dừng Tab của bảng).
     * @param {HTMLElement} el Phần tử chứa
     * @param {string} selector Bộ chọn CSS của phần tử nhận focus
     */
    focusInside: function (el, selector) {
        var target = el && el.querySelector(selector);
        if (target) target.focus();
    },

    /**
     * Nhớ phần tử đang có focus ngay trước khi mở hộp thoại (thường là nút đã mở hộp).
     * Chỉ nhớ MỘT phần tử: web không mở hộp lồng trong hộp — nếu sau này có thì đổi sang ngăn xếp.
     */
    /**
     * Trước khi khung hỏi "Bỏ dữ liệu đang nhập?" lấy focus: nhớ ô nhập đang focus trong hộp (để trả về khi tiếp tục nhập).
     */
    holdFieldFocus: function (dialog) {
        var a = document.activeElement;
        window.appHelpers._heldField = dialog && dialog.contains(a) && a.matches('input, textarea, select') ? a : null;
    },

    /**
     * "Tiếp tục nhập" của khung hỏi "Bỏ dữ liệu đang nhập?": trả focus về ô đã nhớ bằng holdFieldFocus
     * nếu ô vẫn còn trong hộp, nếu không thì về khung hộp (Escape / Tab vẫn dùng được).
     */
    returnFieldFocus: function (dialog) {
        var el = window.appHelpers._heldField;
        window.appHelpers._heldField = null;
        if (el && el.isConnected && dialog.contains(el) && !el.disabled) el.focus();
        else if (dialog) dialog.focus();
    },

    rememberFocus: function () {
        window.appHelpers._focusBeforeDialog = document.activeElement;
    },

    /**
     * Sau khi hộp thoại đóng: trả focus về phần tử đã nhớ nếu nó còn trên trang và bấm được, và chưa có gì khác nhận focus
     * (trang tự đưa focus đi chỗ khác thì giữ nguyên). Chạy sau khi DOM cập nhật xong nên dùng setTimeout.
     */
    restoreFocus: function () {
        var el = window.appHelpers._focusBeforeDialog;
        window.appHelpers._focusBeforeDialog = null;
        setTimeout(function () {
            var lost = !document.activeElement || document.activeElement === document.body;
            if (el && el.isConnected && !el.disabled && lost) el.focus();
        }, 0);
    },

    /** Âm báo đơn mới đang tắt không (nhớ theo trình duyệt; đọc lỗi → coi như đang bật tiếng). */
    isNewOrderSoundMuted: function () {
        try { return localStorage.getItem('coffeeshop.newOrderSoundMuted') === '1'; } catch (e) { return false; }
    },

    setNewOrderSoundMuted: function (muted) {
        try { localStorage.setItem('coffeeshop.newOrderSoundMuted', muted ? '1' : '0'); } catch (e) { /* bỏ qua */ }
    },

    /**
     * Âm báo đơn mới "tinh tinh": hai nốt ngắn tạo bằng Web Audio (không cần file âm thanh).
     * Trình duyệt chỉ cho phát sau lần bấm / chạm đầu tiên trên trang — bộ nghe pointerdown bên dưới mở khóa sẵn.
     */
    playNewOrderSound: function () {
        var ctx = window.appHelpers._audioContext();
        if (!ctx) return;
        if (ctx.state === 'suspended') ctx.resume();
        var start = ctx.currentTime + 0.02;
        [[1318.5, 0], [1760, 0.18]].forEach(function (note) {
            var osc = ctx.createOscillator();
            var gain = ctx.createGain();
            var t = start + note[1];
            osc.type = 'sine';
            osc.frequency.value = note[0];
            gain.gain.setValueAtTime(0.0001, t);
            gain.gain.exponentialRampToValueAtTime(0.25, t + 0.015);
            gain.gain.exponentialRampToValueAtTime(0.0001, t + 0.45);
            osc.connect(gain).connect(ctx.destination);
            osc.start(t);
            osc.stop(t + 0.5);
        });
    },

    _audioContext: function () {
        var AudioCtx = window.AudioContext || window.webkitAudioContext;
        if (!AudioCtx) return null;
        if (!window.appHelpers._audio) window.appHelpers._audio = new AudioCtx();
        return window.appHelpers._audio;
    }
};

// Mở khóa âm thanh ở lần bấm / chạm đầu tiên (chính sách tự phát của trình duyệt), để âm báo đơn mới kêu được
document.addEventListener('pointerdown', function () {
    try {
        var ctx = window.appHelpers._audioContext();
        if (ctx && ctx.state === 'suspended') ctx.resume();
    } catch (e) { /* không có âm thanh thì thôi */ }
}, { once: true, capture: true });

