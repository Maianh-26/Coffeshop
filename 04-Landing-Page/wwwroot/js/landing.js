// Dùng chung cho index.html (trang chủ) và menu.html: trang nào có khối nào thì dựng khối đó.
// Thông tin quán lấy từ js/cau-hinh.js, món và khuyến mãi tải từ API backend (GET api/v1/mon, khuyen-mai — công khai).
// Trang chỉ để giới thiệu: không báo hết món, giá trên món là giá cố định (chủ quán chốt 22/12/2026).
// Backend tắt hoặc lỗi → trang Menu báo không tải được, trang chủ ẩn khối best seller; phần còn lại vẫn hiện.
(function () {
  "use strict";

  const HINH_THEO_KIEU = { CONG_THUC_CO_DINH: "cafe", THEO_SIZE: "tra", BAN_SAN: "banh" };
  const CHO_TOI_DA = 10000;         // ms — quá lâu thì coi như không tải được
  const tien = (n) => Math.round(n).toLocaleString("vi-VN") + "đ";

  const laObj = (x) => typeof x === "object" && x !== null && !Array.isArray(x);
  const mang = (x) => (Array.isArray(x) ? x : []);
  const chu = (x) => (typeof x === "string" || typeof x === "number" ? String(x).trim() : "");
  const so = (x) => (Number.isFinite(x) && x >= 0 ? x : null);

  const quan = typeof QUAN !== "undefined" && laObj(QUAN) ? QUAN : {};
  const gioiThieu = typeof GIOI_THIEU !== "undefined" && laObj(GIOI_THIEU) ? GIOI_THIEU : {};
  const apiGoc = (() => {
    try { return new URL(typeof API_URL === "string" ? API_URL : "", location.href); }
    catch { return null; }
  })();

  // Dữ liệu menu sau khi tải (đổi từ dạng API sang dạng trang dùng).
  let dsDanhMuc = [];   // { ma, ten, hinh }
  let dsMon = [];       // { ma, ten, maDanhMuc, anh, gia }

  // ---------- Tải từ API ----------
  async function layJson(duong, tinHieu) {
    const res = await fetch(new URL("api/v1/" + duong, apiGoc), { signal: tinHieu, headers: { Accept: "application/json" } });
    if (!res.ok) throw new Error("API " + duong + " trả về " + res.status);
    return res.json();
  }

  // GET mon trả theo trang (tối đa 100 món / trang, mặc định đã bỏ món ngừng bán) → tải đủ mọi trang.
  // Trang chủ xếp theo bán chạy (30 ngày) để món bù ở monGioiThieu là món bán chạy; trang Menu xếp theo tên.
  async function layHetMon(tinHieu) {
    const duong = "mon?limit=100" + (co("bang-menu") ? "" : "&sapXep=ban_chay") + "&page=";
    const dau = await layJson(duong + 1, tinHieu);
    if (!laObj(dau)) return mang(dau);
    const soTrang = Math.min(Number(dau.meta?.totalPages) || 1, 20);
    const sau = await Promise.all(Array.from({ length: soTrang - 1 }, (_, i) => layJson(duong + (i + 2), tinHieu)));
    return [dau, ...sau].flatMap((t) => (laObj(t) ? mang(t.data) : []));
  }

  // Ảnh món: đường dẫn tương đối ("images/x.jpg", "/images/mon/…") ghép với địa chỉ API; chỉ nhận http(s).
  function urlAnh(duong) {
    const s = chu(duong);
    if (!s) return "";
    try {
      const u = new URL(s, apiGoc);
      return u.protocol === "http:" || u.protocol === "https:" ? u.href : "";
    } catch { return ""; }
  }

  async function taiMenu() {
    if (!apiGoc) throw new Error("API_URL trong js/cau-hinh.js không hợp lệ");
    const huy = new AbortController();
    const hen = setTimeout(() => huy.abort(), CHO_TOI_DA);
    try {
      // Mỗi món đã kèm tên và kiểu danh mục → dựng luôn danh sách danh mục từ món, không gọi thêm API danh mục.
      const danhMuc = new Map();
      dsMon = (await layHetMon(huy.signal)).filter((m) => laObj(m) && !m.ngungBan)
        .map((m) => {
          // Mỗi món một giá: giá size M (món nào cũng bắt buộc có), không ghi tên size (chủ quán chốt 22/12/2026).
          const m1 = mang(m.kichThuoc).find((k) => laObj(k) && k.maKichThuoc === "M" && k.dangApDung && so(k.giaBan) !== null);
          const ten = chu(m.tenMon), tenDanhMuc = chu(m.tenDanhMuc);
          if (!m1 || !ten || !tenDanhMuc) return null;
          danhMuc.set(m.maDanhMuc, { ma: m.maDanhMuc, ten: tenDanhMuc, hinh: HINH_THEO_KIEU[m.kieuMon] || "cafe" });
          return { ma: m.maTenMon, ten, maDanhMuc: m.maDanhMuc, anh: urlAnh(m.hinhAnh), gia: m1.giaBan };
        })
        .filter(Boolean);
      dsDanhMuc = [...danhMuc.values()].sort((a, b) => a.ma - b.ma);
    } finally {
      clearTimeout(hen);
    }
  }

  // ---------- Dựng phần tử ----------
  // el("p", { class: "x" }, "chữ", con...) — chữ luôn đi qua createTextNode, không chèn HTML từ API.
  function el(tag, attrs, ...children) {
    const node = document.createElement(tag);
    for (const [k, v] of Object.entries(attrs || {})) {
      if (v === null || v === undefined || v === false) continue;
      node.setAttribute(k, v === true ? "" : v);
    }
    for (const c of children.flat()) {
      if (c === null || c === undefined || c === "") continue;
      node.append(c instanceof Node ? c : document.createTextNode(c));
    }
    return node;
  }

  const hinhCua = (maDm) => (dsDanhMuc.find((d) => d.ma === maDm) || { hinh: "cafe" }).hinh;

  // Món chưa có ảnh hoặc ảnh lỗi → hình vẽ nét mảnh theo danh mục (symbol trong index.html / menu.html).
  function hinhVe(maDm) {
    const svg = document.createElementNS("http://www.w3.org/2000/svg", "svg");
    svg.setAttribute("class", "hinh-du-phong");
    svg.setAttribute("aria-hidden", "true");
    svg.setAttribute("focusable", "false");
    const use = document.createElementNS("http://www.w3.org/2000/svg", "use");
    use.setAttribute("href", "#h-" + hinhCua(maDm));
    svg.append(use);
    return svg;
  }
  function anhMon(mon, tai) {
    if (!mon.anh) return hinhVe(mon.maDanhMuc);
    const img = el("img", { src: mon.anh, alt: "", width: 480, height: 480, loading: tai || "lazy", decoding: "async" });
    img.addEventListener("error", () => img.replaceWith(hinhVe(mon.maDanhMuc)), { once: true });
    return img;
  }

  function chay(ten, ham) {
    try { ham(); } catch (e) { console.error("Không dựng được phần " + ten, e); }
  }

  // Món theo mã trong cau-hinh.js (đổi tên trên web admin không ảnh hưởng). Mã không còn trong menu thì bù bằng món bán chạy.
  function monGioiThieu(dsMa, soLuong, canAnh) {
    const hopLe = (m) => m && (!canAnh || m.anh);
    const chon = mang(dsMa).map((ma) => {
      const m = dsMon.find((x) => x.ma === ma);
      if (!m) console.warn("Món mã " + ma + " trong GIOI_THIEU không còn trong menu — đã thay bằng món bán chạy.");
      return m;
    }).filter(hopLe);
    return [...new Set([...chon, ...dsMon.filter(hopLe)])].slice(0, soLuong);
  }

  // ---------- Phần không cần API ----------
  const co = (id) => document.getElementById(id);

  function dienThongTin() {
    document.querySelectorAll("[data-quan]").forEach((node) => {
      const giaTri = chu(quan[node.dataset.quan]);
      if (giaTri) node.textContent = giaTri;
      else if (node.classList.contains("hero-mo-ta")) node.remove();
    });

    const gio = co("hero-gio");
    if (!gio) return;
    if (chu(quan.gioMoCua)) gio.append(el("i", { class: "bi bi-clock", "aria-hidden": "true" }), " Mở cửa " + chu(quan.gioMoCua));
    else gio.remove();
  }

  function dungVeQuan() {
    if (!co("gioi-thieu")) return;
    const doan = (Array.isArray(quan.veQuan) ? quan.veQuan : [quan.veQuan]).map(chu).filter(Boolean);
    const veQuan = document.getElementById("ve-quan-noi-dung");
    doan.forEach((d) => veQuan.append(el("p", null, d)));

    const anh = chu(quan.anhVeQuan);
    if (anh) {
      const img = el("img", { src: anh, alt: "", width: 480, height: 600, loading: "lazy", decoding: "async" });
      const khung = document.getElementById("ve-quan-hinh");
      const cu = khung.firstElementChild;
      img.addEventListener("error", () => img.replaceWith(cu), { once: true });
      khung.replaceChildren(img);
    }

    const diem = document.getElementById("diem-ds");
    mang(quan.diemNoiBat).filter((d) => laObj(d) && chu(d.tieuDe)).forEach((d) =>
      diem.append(el("li", null,
        el("span", { class: "diem-icon", "aria-hidden": "true" }, el("i", { class: "bi " + (chu(d.icon) || "bi-cup-hot") })),
        el("div", null, el("h3", null, chu(d.tieuDe)), chu(d.moTa) ? el("p", null, chu(d.moTa)) : null))));
    if (!diem.children.length) diem.remove();

    if (!doan.length && !document.getElementById("diem-ds")) co("gioi-thieu").hidden = true;
  }

  function dungLienHe() {
    const ds = document.getElementById("lien-he-ds");
    const diaChi = chu(quan.diaChi), banDo = chu(quan.banDo), gio = chu(quan.gioMoCua);
    const dienThoai = chu(quan.dienThoai), facebook = chu(quan.facebook);
    const muc = [];
    if (diaChi) muc.push(["bi-geo-alt", "Địa chỉ", banDo ? el("a", { href: banDo, target: "_blank", rel: "noopener" }, diaChi) : diaChi]);
    if (gio) muc.push(["bi-clock", "Giờ mở cửa", gio]);
    if (dienThoai) muc.push(["bi-telephone", "Điện thoại", el("a", { href: "tel:" + dienThoai.replace(/[^\d+]/g, "") }, dienThoai)]);
    if (facebook) muc.push(["bi-facebook", "Facebook", el("a", { href: facebook, target: "_blank", rel: "noopener" }, "Nhắn tin cho quán")]);

    if (!muc.length) {
      ds.replaceWith(el("p", { class: "lien-he-trong" }, "Địa chỉ, giờ mở cửa và số điện thoại của quán sẽ có ở đây."));
      return;
    }
    muc.forEach(([icon, nhan, giaTri]) =>
      ds.append(el("div", { class: "lien-he-muc" },
        el("dt", null, el("i", { class: "bi " + icon, "aria-hidden": "true" }), nhan),
        el("dd", null, giaTri))));
  }

  // ---------- Phần dựng từ menu ----------
  // Ảnh ghép đầu trang: món 1 vào vòm lớn, món 2 vào ô tròn, món 3 vào vòm nhỏ.
  function dungHero() {
    if (!co("hero-hinh")) return;
    const o = document.querySelectorAll("#hero-hinh .ghep");
    const mon = monGioiThieu(gioiThieu.dauTrang, o.length, true);
    mon.forEach((m, i) => {
      const img = anhMon(m, "eager");
      if (i === 0) img.setAttribute("fetchpriority", "high");
      o[i].replaceChildren(img);
      o[i].hidden = false;
    });
    document.getElementById("hero-hinh").classList.toggle("chi-mot", mon.length < 2);
  }

  // Dòng khuyến mãi (trang chủ): khuyến mãi đang chạy, đếm các món có trên landing. Không có hoặc lỗi → ẩn dòng.
  async function taiKhuyenMai() {
    const dong = co("khuyen-mai");
    if (!dong) return;
    const km = mang(await layJson("khuyen-mai?dangApDung=true", AbortSignal.timeout(CHO_TOI_DA)))
      .filter((k) => laObj(k) && k.phanTramGiam > 0)
      .map((k) => ({ giam: k.phanTramGiam, soMon: dsMon.filter((m) => mang(k.maTenMons).includes(m.ma)).length, ngay: /^(\d{4})-(\d\d)-(\d\d)/.exec(chu(k.ngayKetThuc)) }))
      .find((k) => k.soMon && k.ngay);
    dong.hidden = !km;
    if (!km) return;
    dong.replaceChildren(
      el("strong", null, "Đang giảm " + km.giam.toLocaleString("vi-VN") + "%"),
      " cho " + km.soMon + " món, đến hết " + km.ngay[3] + "/" + km.ngay[2] + "/" + km.ngay[1]);
  }

  // Khối "Món best seller của quán" (trang chủ): 3 thẻ ảnh vòm, tên + giá.
  function dungBestSeller() {
    const khoi = co("best-seller");
    if (!khoi) return;
    const mon = monGioiThieu(gioiThieu.noiBat, 3, false);
    khoi.hidden = !mon.length;
    if (!mon.length) return;

    const ds = co("nen-thu-ds");
    ds.replaceChildren(...mon.map((m) =>
      el("li", { class: "the-nen-thu" },
        el("div", { class: "anh-nen-thu vom nen-" + hinhCua(m.maDanhMuc) }, anhMon(m)),
        el("h3", null, m.ten),
        el("p", { class: "gia-tu" }, tien(m.gia)))));

    // Chỉ khi thành băng vuốt ngang (điện thoại) mới cho dừng phím Tab để cuộn bằng phím mũi tên.
    const capNhatCuon = () => {
      if (ds.scrollWidth > ds.clientWidth + 1) ds.tabIndex = 0;
      else ds.removeAttribute("tabindex");
    };
    capNhatCuon();
    window.addEventListener("resize", capNhatCuon);
  }

  function theMon(mon) {
    return el("li", { class: "the-mon" },
      el("div", { class: "anh-mon nen-" + hinhCua(mon.maDanhMuc) }, anhMon(mon)),
      el("div", { class: "the-mon-chu" },
        el("h3", null, mon.ten),
        el("p", { class: "gia" }, tien(mon.gia))));
  }

  function nhomDanhMuc(dm, i) {
    const id = "dm-" + i;
    return el("section", { class: "nhom", "data-danh-muc": dm.ma, "aria-labelledby": id },
      el("h2", { id, class: "nhom-ten" }, dm.ten),
      el("ul", { class: "luoi-mon" }, dsMon.filter((m) => m.maDanhMuc === dm.ma).map(theMon)));
  }

  function dungMenu() {
    const bang = document.getElementById("bang-menu");
    if (!dsDanhMuc.length) {
      bang.removeAttribute("aria-busy");
      bang.replaceChildren(el("p", { class: "trang-thai-menu", role: "status" }, "Menu đang được cập nhật, mời bạn xem tại quầy."));
      return;
    }
    bang.replaceChildren(...dsDanhMuc.map(nhomDanhMuc));
    bang.removeAttribute("aria-busy");
  }

  // Tab danh mục (mẫu tablist của WAI-ARIA). Danh mục đang xem ghi trên địa chỉ (?danh-muc=<mã>): tải lại trang hay gửi link vẫn đúng tab.
  function dungTab() {
    const thanh = co("tab-danh-muc");
    const panel = co("bang-menu");
    if (dsDanhMuc.length < 2) {
      thanh.parentElement.style.position = "static";   // không có tab thì hàng tiêu đề không cần dính
      thanh.remove();
      return;
    }
    thanh.setAttribute("role", "tablist");
    panel.setAttribute("role", "tabpanel");
    panel.tabIndex = 0;
    panel.classList.add("co-tab");

    const tabs = dsDanhMuc.map((d, i) =>
      el("button", {
        type: "button", role: "tab", class: "tab", id: "tab-" + i, "data-loc": d.ma,
        "aria-selected": "false", "aria-controls": "bang-menu", tabindex: "-1",
      }, d.ten));
    thanh.replaceChildren(...tabs);

    function chon(tab, datFocus) {
      tabs.forEach((t) => {
        const dangChon = t === tab;
        t.setAttribute("aria-selected", dangChon ? "true" : "false");
        t.tabIndex = dangChon ? 0 : -1;
      });
      panel.setAttribute("aria-labelledby", tab.id);
      // Chừa chỗ cho hàng đang dính (màn hẹp: hàng tab, màn rộng: cả hàng Menu + tab) khi trang cuộn tới bảng món.
      panel.style.scrollMarginTop = Math.max(thanh.offsetHeight, thanh.parentElement.offsetHeight) + 4 + "px";
      panel.querySelectorAll(".nhom").forEach((n) => { n.hidden = n.dataset.danhMuc !== tab.dataset.loc; });
      if (datFocus) tab.focus({ preventScroll: true });
    }

    // Khách bấm tab (hoặc phím mũi tên): đang cuộn sâu thì kéo về món đầu tiên của danh mục mới, ngay dưới hàng tab đang dính.
    function khachChon(tab, datFocus) {
      chon(tab, datFocus);
      if (panel.getBoundingClientRect().top < thanh.getBoundingClientRect().bottom) panel.scrollIntoView({ block: "start", behavior: "instant" });
      history.replaceState(null, "", "?danh-muc=" + encodeURIComponent(tab.dataset.loc));
    }

    tabs.forEach((tab, i) => {
      tab.addEventListener("click", () => khachChon(tab, false));
      tab.addEventListener("keydown", (e) => {
        const dich = { ArrowRight: i + 1, ArrowLeft: i - 1, Home: 0, End: tabs.length - 1 }[e.key];
        if (dich === undefined) return;
        e.preventDefault();
        khachChon(tabs[(dich + tabs.length) % tabs.length], true);
      });
    });
    const maTrenDiaChi = new URLSearchParams(location.search).get("danh-muc");
    chon(tabs.find((t) => t.dataset.loc === maTrenDiaChi) || tabs[0], false);
  }

  // Không tải được: trang Menu báo lỗi và ẩn tab (hiện lại khi tải được); trang chủ ẩn khối best seller.
  function baoLoiMenu(loi) {
    console.error("Không tải được menu từ API " + (apiGoc ? apiGoc.href : "(chưa cấu hình)"), loi);
    if (co("best-seller")) co("best-seller").hidden = true;
    const bang = co("bang-menu");
    if (!bang) return;
    bang.removeAttribute("aria-busy");
    bang.removeAttribute("role");
    bang.removeAttribute("tabindex");
    bang.classList.remove("co-tab");
    // Giữ vùng role="status" đang có (trình đọc màn hình đọc thay đổi chữ trong đó), chỉ đổi nội dung.
    let thongBao = bang.querySelector(".trang-thai-menu[role=status]");
    if (!thongBao) { thongBao = el("p", { class: "trang-thai-menu", role: "status" }); bang.replaceChildren(thongBao); }
    thongBao.textContent = "Chưa tải được menu. Tải lại trang sau ít phút hoặc xem menu tại quầy.";
    const tab = co("tab-danh-muc");
    if (tab) tab.hidden = true;
  }

  // ---------- Trang trí Tết kiểu cắt giấy (bật / tắt bằng TET trong cau-hinh.js) ----------
  // Hình vẽ cố định trong code, chỉ để trang trí nên ẩn với trình đọc màn hình.
  // Mỗi mảng giấy có một lớp tối lệch xuống dưới (độ dày tờ giấy), không dùng màu chuyển.
  const CANH = "M0 -1C-3.6 -2.8 -5.4 -6.6 -4.4 -9.6c.8-1.9 2.7-2.1 3.6-.8L0 -9.3l.8-1.1c.9-1.3 2.8-1.1 3.6.8C5.4 -6.6 3.6 -2.8 0 -1z";
  const svgTet = (lop, khung, noiDung, them = "") =>
    '<svg class="' + lop + '" viewBox="' + khung + '"' + them + ' aria-hidden="true" focusable="false">' + noiDung + "</svg>";

  // Bông đào: soGoc = các góc cánh (bông nghiêng chỉ thấy 3 cánh), mỗi bông xoay và to nhỏ khác nhau.
  function hoa(x, y, co, xoay, soGoc = [0, 72, 144, 216, 288]) {
    const canh = soGoc.map((g) => '<path d="' + CANH + '" transform="rotate(' + g + ')"/>').join("");
    return '<g class="bong-dao" transform="translate(' + x + " " + y + ") rotate(" + xoay + ") scale(" + co + ')">' +
      '<g class="bong-hoa" transform="translate(.8 1.2)">' + canh + '</g><g class="canh-hoa">' + canh + "</g>" +
      '<circle class="nhuy" r="1.9"/></g>';
  }
  const nu = (x, y, xoay) => '<ellipse class="nu" cx="' + x + '" cy="' + y + '" rx="2.3" ry="3.3" transform="rotate(' + xoay + " " + x + " " + y + ')"/>';

  // Đèn lồng (đỉnh thân ở 0,0) và bao lì xì, đều treo bằng sợi chỉ từ điểm (x, y), dài `day`.
  const THAN_DEN = "M0 1C21 1 24 45 0 45S-21 1 0 1z";
  const DEN = '<rect class="vang" x="-8" y="-3" width="16" height="5" rx="1.5"/>' +
    '<path class="bong-giay" transform="translate(2 2.5)" d="' + THAN_DEN + '"/><path class="giay" d="' + THAN_DEN + '"/>' +
    '<path class="sang" d="M-12 9C-17 18-17 30-12 38C-14 29-14 19-12 9z"/>' +
    '<path class="khe" d="M0 4V42M-9 6C-14 16-14 31-9 42M9 6C14 16 14 31 9 42"/>' +
    '<rect class="vang" x="-7" y="43" width="14" height="5" rx="1.5"/><path class="soi" d="M0 48V56"/>' +
    '<path class="bong-giay" transform="translate(1 1.5)" d="M-3 55H3L4.5 72H-4.5z"/><path class="giay" d="M-3 55H3L4.5 72H-4.5z"/>';
  const LI_XI = '<rect class="bong-giay" x="-12" y="0" width="24" height="33" rx="2" transform="translate(2 2.5)"/>' +
    '<rect class="giay" x="-12" y="0" width="24" height="33" rx="2"/><path class="nap" d="M-12 1L0 12L12 1z"/>' +
    '<circle class="vang" cx="0" cy="13" r="4.2"/><circle class="giay" cx="0" cy="13" r="1.6"/><path class="vien-vang" d="M-8 27H8"/>';
  const treo = (hinh, x, y, day, co, giay) =>
    '<g class="lac" style="--lac:' + giay + 's"><path class="soi" d="M' + x + " " + y + "V" + (y + day) + '"/>' +
    '<g transform="translate(' + x + " " + (y + day) + ") scale(" + co + ')">' + hinh + "</g></g>";

  // Đầu trang: cành đào giấy mọc từ mép trái màn hình, rủ xuống trên tiêu đề; treo 2 đèn lồng và 1 bao lì xì.
  function canhTreo() {
    const nghieng = [-60, 0, 60];
    return svgTet("tet-canh-treo", "0 -8 240 116",
      treo(DEN, 52, 15, 18, 1, 4.2) + treo(LI_XI, 140, 23, 16, 1, 3.4) + treo(DEN, 204, 35, 14, 0.72, 5) +
      '<g class="than-canh"><path class="bong-than" transform="translate(1 2)" d="M-900 -6C-560 -4 -240 2 0 9C60 11 130 14 236 40L235 44C128 20 60 21 0 19C-240 13 -560 12 -900 14Z"/>' +
      '<path d="M-900 -6C-560 -4 -240 2 0 9C60 11 130 14 236 40L235 44C128 20 60 21 0 19C-240 13 -560 12 -900 14Z"/>' +
      '<path d="M62 12C72 5 82 2 96 2L96 5C84 6 74 9 65 15Z"/><path d="M150 25C160 16 172 12 186 12L186 15C174 16 163 21 153 29Z"/>' +
      '<path d="M100 16C106 24 108 32 106 40L103 39C104 32 102 25 97 17Z"/></g>' +
      hoa(30, 11, 1.05, 12) + hoa(96, 3, 0.8, -25) + hoa(122, 17, 1.12, 38) + hoa(186, 12, 0.85, 8, nghieng) +
      hoa(222, 37, 0.95, -15) + hoa(105, 41, 0.68, 170, nghieng) +
      nu(12, 12, -20) + nu(78, 7, 30) + nu(162, 22, -40) + nu(238, 43, 60));
  }

  // Dải ruy băng đỏ võng ngang mép trên một khối, nơ ở giữa.
  const NO = '<path d="M0 8C-8-2-26-4-24 8C-22 18-8 14 0 8zM0 8C8-2 26-4 24 8C22 18 8 14 0 8z"/>' +
    '<path d="M-2 12L-12 38L-6 34L-3 40L1 13zM2 12L12 36L6 33L4 40L-.5 13z"/><rect x="-4.5" y="3" width="9" height="10" rx="2"/>';
  const DAY = "M0 6Q150 38 300 6Q450 38 600 6Q750 38 900 6Q1050 38 1200 6";
  function ruyBang(khoi) {
    if (!khoi) return;
    khoi.classList.add("co-ruy-bang");
    khoi.insertAdjacentHTML("afterbegin",
      svgTet("tet-day", "0 0 1200 40", '<path class="bong-day" d="' + DAY + '"/><path class="day" d="' + DAY + '"/>', ' preserveAspectRatio="none"') +
      svgTet("tet-no", "-28 -6 56 48", '<g class="bong-giay" transform="translate(1.5 2)">' + NO + '</g><g class="giay">' + NO + "</g>"));
  }

  // Chân trang: hai đèn lồng treo từ mép trên, sáng nhẹ trên nền espresso.
  const denChan = () => svgTet("tet-den-chan", "0 0 120 150", treo(DEN, 35, 0, 26, 1, 4.6) + treo(DEN, 86, 0, 54, 0.8, 3.8));

  // Cánh đào rơi: mỗi cánh tách ra từ một bông (hoặc một đoạn thân) trên cành ở đầu trang,
  // gió đẩy chéo sang phải, rơi chậm qua cả trang tới chân trang rồi tan. Cánh rơi xong thì xóa.
  function canhRoi(canh) {
    const lop = el("div", { class: "dao-roi", "aria-hidden": "true" });
    document.body.append(lop);
    const cao = () => document.documentElement.scrollHeight;
    // Chiều cao trang đổi (khối Best seller tải xong sau) thì điểm cuối của mọi cánh đổi theo (--day trong CSS).
    const datCao = () => { lop.style.height = "0"; const h = cao(); lop.style.height = h + "px"; lop.style.setProperty("--day", h + "px"); };
    datCao();
    new ResizeObserver(datCao).observe(document.body);

    const dienThoai = window.matchMedia("(max-width: 700px)");
    const toiDa = () => (dienThoai.matches ? 16 : 28);
    const ngauNhien = (a, b) => a + Math.random() * (b - a);
    let dangRoi = 0;

    // Điểm bắt đầu (tọa độ trên trang): giữa một bông, hoặc một điểm trên thân cành (thân kéo dài tới mép trái).
    function diemTrenCanh() {
      const bong = canh.querySelectorAll(".bong-dao");
      if (bong.length && Math.random() < 0.75) {
        const r = bong[Math.floor(Math.random() * bong.length)].getBoundingClientRect();
        return [r.left + r.width / 2 + scrollX, r.top + r.height / 2 + scrollY];
      }
      const r = canh.getBoundingClientRect();
      return [ngauNhien(0, r.right) + scrollX, r.top + r.height * 0.12 + scrollY];
    }

    function tha(daRoiTruoc) {
      if (document.hidden || dangRoi >= toiDa()) return;
      const [x, y] = diemTrenCanh();
      const gio = ngauNhien(0.1, 0.7) * innerWidth;       // gió đẩy sang phải
      const bot = ngauNhien(30, 160);                   // tan dần ở chân trang, cách đáy trang bấy nhiêu px
      const den = cao() - bot;
      const giay = Math.max(8, (den - y) / ngauNhien(55, 85)); // rơi khoảng 55–85 px mỗi giây
      const motCanh = el("span", {
        style: "--x0:" + x.toFixed(0) + "px;--y0:" + y.toFixed(0) + "px;--dx:" + gio.toFixed(0) + "px;--bot:" + bot.toFixed(0) +
          "px;--co:" + ngauNhien(10, 16).toFixed(1) + "px;--giay:" + giay.toFixed(1) + "s;--lac:" + ngauNhien(2.4, 4.2).toFixed(1) +
          "s;--lech:" + ngauNhien(30, 80).toFixed(0) + "px;--cho:" + (daRoiTruoc ? -ngauNhien(0, giay) : 0).toFixed(1) + "s",
      });
      motCanh.innerHTML = '<svg viewBox="-6 -11 12 11"><path d="' + CANH + '"/></svg>';
      motCanh.addEventListener("animationend", (e) => {
        if (e.target !== motCanh) return;
        motCanh.remove();
        dangRoi--;
      });
      lop.append(motCanh);
      dangRoi++;
    }

    // Mở trang (hoặc quay lại tab sau khi ẩn lâu): đã có sẵn cánh đang bay dọc trang, cuộn tới đâu cũng thấy.
    // Tab đang ẩn thì tha() không thả cánh nào → phải dừng vòng lặp, kẻo treo trang; hiện tab lại sẽ lấp đầy.
    const lapDay = () => { while (!document.hidden && dangRoi < Math.round(toiDa() * 0.6)) tha(true); };
    lapDay();
    document.addEventListener("visibilitychange", () => { if (!document.hidden) lapDay(); });
    setInterval(() => tha(false), 1700);
  }

  function dungTet() {
    if (typeof TET === "undefined" || TET !== true) return;
    document.documentElement.classList.add("tet");

    ruyBang(co("best-seller"));
    ruyBang(document.querySelector(".trang-menu"));
    const chan = document.querySelector(".lien-he");
    if (chan) { chan.classList.add("co-den"); chan.insertAdjacentHTML("afterbegin", denChan()); }

    const hero = document.querySelector(".hero");
    if (!hero) return;
    hero.insertAdjacentHTML("afterbegin", canhTreo());
    if (!window.matchMedia("(prefers-reduced-motion: reduce)").matches) canhRoi(hero.querySelector(".tet-canh-treo"));
  }

  document.getElementById("nam").textContent = new Date().getFullYear();
  chay("thông tin quán", dienThongTin);
  chay("về quán", dungVeQuan);
  chay("liên hệ", dungLienHe);
  chay("trang trí Tết", dungTet);

  // Đang tải (dòng này do JS tạo, nên tắt JS thì chỉ còn câu trong <noscript>).
  const bangMenu = co("bang-menu");
  if (bangMenu) {
    bangMenu.setAttribute("aria-busy", "true");
    bangMenu.replaceChildren(el("p", { class: "trang-thai-menu", role: "status" }, "Đang tải menu…"));
  }

  // Backend chưa chạy (hoặc đang khởi động) → tự thử lại mỗi 5 giây, tối đa 2 phút.
  const THU_LAI_MS = 5000, SO_LAN_THU = 24;
  let lanThu = 0;
  function tai() {
    taiMenu().then(() => {
      chay("ảnh đầu trang", dungHero);
      chay("món best seller", dungBestSeller);
      taiKhuyenMai().catch((e) => console.error("Không tải được khuyến mãi", e));
      if (!bangMenu) return;
      const tab = co("tab-danh-muc");
      if (tab) tab.hidden = false;
      try {
        dungMenu();
        dungTab();
      } catch (e) {
        baoLoiMenu(e);
      }
    }, (loi) => {
      baoLoiMenu(loi);
      if (++lanThu < SO_LAN_THU) setTimeout(tai, THU_LAI_MS);
    });
  }
  tai();
})();
