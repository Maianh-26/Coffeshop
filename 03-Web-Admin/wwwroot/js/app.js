// Các hàm JavaScript được gọi từ C# (Utilities/JsHelpers.cs, Components/Modal.razor, trang Đơn hàng, xuất Excel)

// Khổ giấy in nhiệt K80 / K58, đơn vị mm: vùng in được, cỡ chữ (px), độ rộng 3 cột số và khe giữa tên hàng với cột số
const receiptPapers = {
    80: { content: 72, font: 12, quantity: 7, price: 15, total: 16, gap: 2 },
    58: { content: 48, font: 11, quantity: 5, price: 13, total: 15, gap: 1 }
};

function receiptCss(width) {
    const paper = receiptPapers[width];
    const small = paper.font - 1;
    const narrow = width === 58;

    return `
        @page { margin: 0; }
        * { box-sizing: border-box; }
        html { margin: 0; padding: 0; }
        body {
            width: ${width}mm;
            margin: 0;
            padding: 2mm ${(width - paper.content) / 2}mm 8mm;
            font: ${paper.font}px/1.5 Arial, 'Segoe UI', sans-serif;
            color: #000;
            overflow-wrap: anywhere;
            -webkit-print-color-adjust: exact;
            print-color-adjust: exact;
        }
        table { width: 100%; border-collapse: collapse; table-layout: fixed; }
        td, th { padding: 1px 0; vertical-align: top; }

        .r-center { text-align: center; }
        .r-right { text-align: right; }
        .r-small { font-size: ${small}px; }

        .r-head { margin-bottom: 8px; }
        .r-shop { margin-bottom: 2px; font-size: ${paper.font + 4}px; font-weight: 700; text-transform: uppercase; }
        .r-title { margin-top: 6px; font-size: ${paper.font + 3}px; font-weight: 700; }

        .r-info { margin: 2px 0 6px; }
        .r-info td { padding-bottom: 2px; white-space: ${narrow ? "normal" : "nowrap"}; }

        .c-qty { width: ${paper.quantity}mm; }
        .c-price { width: ${paper.price}mm; }
        .c-total { width: ${paper.total}mm; }
        .r-items thead th { padding: 3px 0; border-block: 1px dashed #000; font-weight: 700; text-align: left; }
        .r-items :is(td, th):first-child { padding-right: ${paper.gap}mm; }
        .r-items .r-num {
            padding-left: 2px;
            ${narrow ? `font-size: ${small}px;` : ""}
            font-variant-numeric: tabular-nums;
            text-align: right;
            white-space: nowrap;
        }
        .r-items .r-num:nth-child(2) { padding-left: 0; text-align: center; }

        .r-line td { padding-top: 6px; }
        .r-topping td { padding-top: 2px; font-size: ${small}px; }
        .r-topping td:first-child { padding-left: 8px; }
        .r-note td { padding: 2px 0 2px 8px; font-size: ${small}px; font-style: italic; }
        .r-line, .r-topping, .r-note { break-inside: avoid; }
        .r-sum td { padding: 6px 0 4px; border-top: 1px dashed #000; font-weight: 700; }

        .r-row { display: flex; align-items: baseline; justify-content: space-between; gap: 8px; }
        .r-money { font-variant-numeric: tabular-nums; white-space: nowrap; }
        .r-total { margin-top: 6px; font-size: ${paper.font + 4}px; font-weight: 700; }
        .r-words { margin: 2px 0 6px; font-size: ${small}px; font-style: italic; }
        .r-paid { font-weight: 700; }
        .r-thanks { margin-top: 10px; padding-top: 6px; border-top: 1px dashed #000; font-style: italic; }`;
}

const newOrderSoundKey = "coffeeshop.newOrderSoundMuted";

let audio = null;              // AudioContext dùng chung cho mọi lần kêu
let focusBeforeDialog = null;  // nút đã mở hộp thoại
let heldField = null;          // ô đang gõ lúc hiện câu hỏi "Bỏ dữ liệu đang nhập?"

function audioContext() {
    const AudioContext = window.AudioContext || window.webkitAudioContext;
    if (AudioContext) audio ??= new AudioContext();
    if (audio?.state === "suspended") audio.resume();
    return audio;
}

// Trình duyệt chỉ cho phát tiếng sau lần bấm đầu tiên trên trang
document.addEventListener("pointerdown", () => {
    try {
        audioContext();
    } catch {
        // Máy không có âm thanh
    }
}, { once: true, capture: true });

window.appHelpers = {
    // ---- Tải file ----

    downloadFile(fileName, bytes, mimeType) {
        const link = document.createElement("a");
        link.href = URL.createObjectURL(new Blob([bytes], { type: mimeType }));
        link.download = fileName;
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 1000);   // chờ trình duyệt kịp bắt đầu tải
    },

    // ---- Hóa đơn ----

    // Chép mẫu hóa đơn vào một iframe đúng khổ giấy: rộng cố định, cao theo nội dung như giấy cuộn
    buildReceiptFrame(selector, paperWidth, parent) {
        const source = document.querySelector(selector);
        if (!source) throw new Error("Không tìm thấy mẫu hóa đơn: " + selector);

        const frame = document.createElement("iframe");
        frame.className = "receipt-frame";
        frame.title = "Hóa đơn";
        frame.tabIndex = -1;
        frame.style.width = `${paperWidth}mm`;
        parent.replaceChildren(frame);

        try {
            const doc = frame.contentDocument;
            doc.open();
            doc.write(`<!doctype html><html lang="vi"><head><meta charset="utf-8"><title></title>
                <style>${receiptCss(paperWidth)}</style></head><body>${source.innerHTML}</body></html>`);
            doc.close();

            const height = Math.ceil(doc.body.getBoundingClientRect().height);
            const page = doc.createElement("style");
            page.textContent = `@page { size: ${paperWidth}mm ${Math.ceil(height * 25.4 / 96)}mm; margin: 0; }`;   // 96px = 25,4mm
            doc.head.append(page);

            doc.documentElement.style.overflow = "hidden";
            frame.style.height = `${Math.max(height, doc.documentElement.scrollHeight)}px`;
        } catch (error) {
            frame.remove();   // không để lại khung trống
            throw error;
        }
    },

    // ---- Cuộn và focus ----

    // Màn hẹp: khung chi tiết nằm dưới danh sách nên phải cuộn tới
    scrollIntoViewOnNarrow(selector, maxWidth) {
        if (window.innerWidth > maxWidth) return;
        const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        document.querySelector(selector)?.scrollIntoView({ behavior: reduceMotion ? "auto" : "smooth", block: "start" });
    },

    focusInside(element, selector) {
        element?.querySelector(selector)?.focus();
    },

    // Nút vừa bấm bị khóa thì focus rơi ra ngoài hộp → đưa về lại trong hộp
    focusIfOutside(element) {
        if (element && !element.contains(document.activeElement)) element.focus();
    },

    // ---- Hộp thoại (Components/Modal) ----

    rememberFocus() {
        focusBeforeDialog = document.activeElement;
    },

    // Hộp đã đóng: trả focus về nút đã mở hộp, trừ khi trang đã đưa focus đi chỗ khác. Chờ một nhịp cho trang vẽ xong
    restoreFocus() {
        const element = focusBeforeDialog;
        focusBeforeDialog = null;
        setTimeout(() => {
            const lost = !document.activeElement || document.activeElement === document.body;
            if (lost && element?.isConnected && !element.disabled) element.focus();
        });
    },

    // Hiện câu hỏi "Bỏ dữ liệu đang nhập?": nhớ ô đang gõ
    holdFieldFocus(dialog) {
        const active = document.activeElement;
        heldField = dialog?.contains(active) && active.matches("input, textarea, select") ? active : null;
    },

    // Bấm "Tiếp tục nhập": về lại ô đang gõ
    returnFieldFocus(dialog) {
        const field = heldField;
        heldField = null;
        if (field?.isConnected && dialog.contains(field) && !field.disabled) field.focus();
        else dialog?.focus();
    },

    // Escape khi đang mở lịch của ô chọn ngày (Radzen): chỉ đóng lịch. Trả true nếu vừa đóng
    closeOpenPopup() {
        if (!window.Radzen?.popups?.length) return false;
        Radzen.closeAllPopups();
        return true;
    },

    // Escape khi đang gõ dở: ô chưa phát "change" nên Blazor chưa biết giá trị mới. Chỉ phát cho ô gõ chữ / số / ngày,
    // vì ô chọn đã tự phát khi chọn, còn ô chọn tệp phát thừa sẽ thành danh sách rỗng
    commitActiveInput() {
        const active = document.activeElement;
        const typed = "textarea, input:not([type=checkbox], [type=radio], [type=file])";
        if (active?.matches(typed)) active.dispatchEvent(new Event("change", { bubbles: true }));
    },

    // ---- Âm báo đơn mới; lựa chọn tắt tiếng được nhớ theo trình duyệt ----

    isNewOrderSoundMuted() {
        try {
            return localStorage.getItem(newOrderSoundKey) === "1";
        } catch {
            return false;
        }
    },

    setNewOrderSoundMuted(muted) {
        try {
            localStorage.setItem(newOrderSoundKey, muted ? "1" : "0");
        } catch {
            // Trình duyệt chặn lưu: lựa chọn chỉ có tác dụng tới khi tải lại trang
        }
    },

    // Hai nốt ngắn "tinh tinh" tạo bằng Web Audio, không cần file âm thanh
    playNewOrderSound() {
        const context = audioContext();
        if (!context) return;

        for (const [frequency, delay] of [[1318.5, 0], [1760, 0.18]]) {
            const start = context.currentTime + 0.02 + delay;
            const oscillator = context.createOscillator();
            const volume = context.createGain();

            oscillator.frequency.value = frequency;
            volume.gain.setValueAtTime(0.0001, start);
            volume.gain.exponentialRampToValueAtTime(0.25, start + 0.015);
            volume.gain.exponentialRampToValueAtTime(0.0001, start + 0.45);

            oscillator.connect(volume).connect(context.destination);
            oscillator.start(start);
            oscillator.stop(start + 0.5);
        }
    }
};
