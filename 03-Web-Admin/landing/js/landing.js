// Dựng trang: thông tin quán lấy từ js/cau-hinh.js, MENU tải từ API backend
// (GET api/v1/danh-muc, api/v1/mon, api/v1/topping — công khai, không cần đăng nhập).
// Backend tắt hoặc lỗi → khối menu báo không tải được; phần còn lại của trang vẫn hiện bình thường.
(function () {
  "use strict";

  const THU_TU_SIZE = ["M", "L"];   // M bắt buộc, L tùy món (luật của quán); size lạ xếp sau
  const viTriSize = (s) => { const i = THU_TU_SIZE.indexOf(s); return i < 0 ? THU_TU_SIZE.length : i; };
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
  let dsDanhMuc = [];   // { ma, ten, hinh, theoSize }
  let dsMon = [];       // { ten, maDanhMuc, danhMuc, theoSize, anh, gia: [{ size, gia, giaGoc }], tamHet }
  let dsTopping = [];   // { ten, gia }

  // ---------- Tải từ API ----------
  async function layJson(duong, tinHieu) {
    const res = await fetch(new URL("api/v1/" + duong, apiGoc), { signal: tinHieu, headers: { Accept: "application/json" } });
    if (!res.ok) throw new Error("API " + duong + " trả về " + res.status);
    return res.json();
  }

  // GET mon trả theo trang (tối đa 100 món / trang, mặc định đã bỏ món ngừng bán) → tải đủ mọi trang.
  async function layHetMon(tinHieu) {
    const dau = await layJson("mon?limit=100&page=1", tinHieu);
    if (!laObj(dau)) return mang(dau);
    const soTrang = Math.min(Number(dau.meta?.totalPages) || 1, 20);
    const sau = await Promise.all(Array.from({ length: soTrang - 1 }, (_, i) => layJson("mon?limit=100&page=" + (i + 2), tinHieu)));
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
      // Topping lỗi thì chỉ thiếu khối topping, không làm mất cả menu.
      const [dm, dsMonApi, tp] = await Promise.all([
        layJson("danh-muc", huy.signal),
        layHetMon(huy.signal),
        layJson("topping", huy.signal).catch((e) => { console.warn("Không tải được topping", e); return []; }),
      ]);

      dsDanhMuc = mang(dm).filter(laObj)
        .map((d) => ({ ma: d.maDanhMuc, ten: chu(d.tenDanhMuc), hinh: HINH_THEO_KIEU[d.kieuMon] || "cafe", theoSize: d.kieuMon === "THEO_SIZE" }))
        .filter((d) => d.ten && Number.isInteger(d.ma))
        .sort((a, b) => a.ma - b.ma);

      dsMon = dsMonApi.filter((m) => laObj(m) && !m.ngungBan)
        .map((m) => {
          const gia = mang(m.kichThuoc).filter((k) => laObj(k) && k.dangApDung && so(k.giaBan) !== null)
            .sort((a, b) => viTriSize(a.maKichThuoc) - viTriSize(b.maKichThuoc))
            .map((k) => ({ size: chu(k.maKichThuoc), gia: so(k.giaSauGiam) ?? k.giaBan, giaGoc: k.giaBan }));
          const dm = dsDanhMuc.find((d) => d.ma === m.maDanhMuc);
          return { ten: chu(m.tenMon), maDanhMuc: m.maDanhMuc, danhMuc: dm ? dm.ten : "", theoSize: !!dm?.theoSize, anh: urlAnh(m.hinhAnh), gia, tamHet: m.coTheBan === false };
        })
        .filter((m) => m.ten && m.gia.length && m.danhMuc);
      dsDanhMuc = dsDanhMuc.filter((d) => dsMon.some((m) => m.maDanhMuc === d.ma));   // chỉ giữ danh mục có món

      dsTopping = mang(tp).filter((t) => laObj(t) && !t.ngungBan && t.conHang !== false && t.duNguyenLieu !== false && chu(t.tenTopping) && so(t.giaThem) !== null)
        .map((t) => ({ ten: chu(t.tenTopping), gia: t.giaThem }))
        .sort((a, b) => a.gia - b.gia || a.ten.localeCompare(b.ten, "vi"));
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
  const giaThapNhat = (mon) => Math.min(...mon.gia.map((g) => g.gia));

  // Món chưa có ảnh hoặc ảnh lỗi → hình vẽ nét mảnh theo danh mục (symbol trong index.html).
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

  // Món một giá (cà phê, bánh): chỉ ghi giá. Món theo size: luôn ghi tên size, kể cả khi chỉ còn 1 size. Hai size: "M 35.000đ  L 40.000đ". Đang khuyến mãi: giá cũ gạch ngang bên cạnh.
  function soTien(g) {
    return g.giaGoc > g.gia
      ? [el("span", null, tien(g.gia)), " ", el("del", { class: "gia-cu" }, el("span", { class: "visually-hidden" }, "giá cũ "), tien(g.giaGoc))]
      : [tien(g.gia)];
  }
  function giaMon(mon) {
    if (!mon.theoSize) return el("p", { class: "gia" }, soTien(mon.gia[0]));
    return el("ul", { class: "gia gia-size", "aria-label": "Giá theo size" },
      mon.gia.map((g) => el("li", null, el("span", { class: "size" }, g.size), " ", soTien(g))));
  }

  function chay(ten, ham) {
    try { ham(); } catch (e) { console.error("Không dựng được phần " + ten, e); }
  }

  // Món theo danh sách tên trong cau-hinh.js; không khớp tên nào thì lấy món đầu của mỗi danh mục.
  function monGioiThieu(ds, soLuong, canAnh) {
    const hopLe = (m) => m && (!canAnh || m.anh);
    let kq = mang(ds).map(chu).filter(Boolean).map((ten) => {
      const m = dsMon.find((x) => x.ten === ten);
      if (!m) console.warn("Món \"" + ten + "\" trong GIOI_THIEU không còn trong menu — đã bỏ qua.");
      return m;
    }).filter(hopLe);
    if (!kq.length) kq = dsDanhMuc.map((d) => dsMon.find((m) => m.maDanhMuc === d.ma && hopLe(m))).filter(Boolean);
    return kq.slice(0, soLuong);
  }

  // ---------- Phần không cần API ----------
  function dienThongTin() {
    document.querySelectorAll("[data-quan]").forEach((node) => {
      const giaTri = chu(quan[node.dataset.quan]);
      if (giaTri) node.textContent = giaTri;
      else if (node.classList.contains("hero-mo-ta")) node.remove();
    });

    const gio = document.getElementById("hero-gio");
    if (chu(quan.gioMoCua)) gio.append(el("i", { class: "bi bi-clock", "aria-hidden": "true" }), " Mở cửa " + chu(quan.gioMoCua));
    else gio.remove();
  }

  function dungVeQuan() {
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

    if (!doan.length && !document.getElementById("diem-ds")) document.getElementById("ve-quan").hidden = true;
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

  function nhanTamHet(mon) {
    return mon.tamHet ? el("span", { class: "tam-het" }, "Tạm hết") : null;
  }

  function dungNenThu() {
    const mon = monGioiThieu(gioiThieu.noiBat, 4, false);
    if (!mon.length) {
      document.querySelector('.thanh-tren a[href="#mon-nen-thu"]')?.remove();
      return;
    }

    const ds = document.getElementById("nen-thu-ds");
    ds.replaceChildren(...mon.map((m) =>
      el("li", { class: "the-nen-thu nen-" + hinhCua(m.maDanhMuc) + (m.tamHet ? " het" : "") },
        el("div", { class: "anh-nen-thu vom" }, anhMon(m), nhanTamHet(m)),
        el("p", { class: "nhan-danh-muc" }, m.danhMuc),
        el("h3", null, m.ten),
        el("p", { class: "gia-tu" }, m.gia.length > 1 ? "từ " + tien(giaThapNhat(m)) : m.theoSize ? [m.gia[0].size + " ", soTien(m.gia[0])] : soTien(m.gia[0])))));
    document.getElementById("mon-nen-thu").hidden = false;

    // Chỉ khi thành băng vuốt ngang (điện thoại) mới cho dừng phím Tab để cuộn bằng phím mũi tên.
    const capNhatCuon = () => {
      if (ds.scrollWidth > ds.clientWidth + 1) ds.tabIndex = 0;
      else ds.removeAttribute("tabindex");
    };
    capNhatCuon();
    window.addEventListener("resize", capNhatCuon);
  }

  function theMon(mon) {
    return el("li", { class: "the-mon" + (mon.tamHet ? " het" : "") },
      el("div", { class: "anh-mon nen-" + hinhCua(mon.maDanhMuc) }, anhMon(mon), nhanTamHet(mon)),
      el("div", { class: "the-mon-chu" },
        el("h4", null, mon.ten),
        giaMon(mon)));
  }

  function khoiTopping() {
    return el("div", { class: "topping" },
      el("h4", null, "Thêm topping"),
      el("ul", null, dsTopping.map((t) =>
        el("li", null, t.ten, el("span", { class: "topping-gia" }, "+" + tien(t.gia))))));
  }

  function nhomDanhMuc(dm, i) {
    const id = "dm-" + i;
    return el("section", { class: "nhom", "data-danh-muc": dm.ma, "aria-labelledby": id },
      el("h3", { id, class: "nhom-ten" }, dm.ten),
      el("ul", { class: "luoi-mon" }, dsMon.filter((m) => m.maDanhMuc === dm.ma).map(theMon)),
      dm.theoSize && dsTopping.length ? khoiTopping() : null);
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

    // Phụ đề: danh mục nào có món 2 size thì ghi ra (theo dữ liệu, không ghi cứng).
    const coHaiSize = dsDanhMuc.filter((d) => dsMon.some((m) => m.maDanhMuc === d.ma && m.gia.length > 1)).map((d) => d.ten.toLowerCase());
    const phuDe = document.getElementById("menu-so-mon");
    if (coHaiSize.length) phuDe.textContent = "Món " + coHaiSize.join(", ") + " có size M và L.";
    else phuDe.remove();
  }

  // Tab danh mục (mẫu tablist của WAI-ARIA).
  function dungTab() {
    const thanh = document.getElementById("tab-danh-muc");
    const panel = document.getElementById("bang-menu");
    if (dsDanhMuc.length < 2) {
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
      panel.querySelectorAll(".nhom").forEach((n) => { n.hidden = n.dataset.danhMuc !== tab.dataset.loc; });
      if (datFocus) tab.focus();
    }

    tabs.forEach((tab, i) => {
      tab.addEventListener("click", () => chon(tab, false));
      tab.addEventListener("keydown", (e) => {
        const dich = { ArrowRight: i + 1, ArrowLeft: i - 1, Home: 0, End: tabs.length - 1 }[e.key];
        if (dich === undefined) return;
        e.preventDefault();
        chon(tabs[(dich + tabs.length) % tabs.length], true);
      });
    });
    chon(tabs[0], false);
  }

  // Không tải được: khối menu báo lỗi; ẩn tab, phụ đề và liên kết "Món nên thử" (hiện lại khi tải được).
  function baoLoiMenu(loi) {
    console.error("Không tải được menu từ API " + (apiGoc ? apiGoc.href : "(chưa cấu hình)"), loi);
    const bang = document.getElementById("bang-menu");
    bang.removeAttribute("aria-busy");
    bang.removeAttribute("role");
    bang.removeAttribute("tabindex");
    bang.classList.remove("co-tab");
    // Giữ vùng role="status" đang có (trình đọc màn hình đọc thay đổi chữ trong đó), chỉ đổi nội dung.
    let thongBao = bang.querySelector(".trang-thai-menu[role=status]");
    if (!thongBao) { thongBao = el("p", { class: "trang-thai-menu", role: "status" }); bang.replaceChildren(thongBao); }
    thongBao.textContent = "Chưa tải được menu. Tải lại trang sau ít phút hoặc xem menu tại quầy.";
    anTheoMenu(true);
  }

  function anTheoMenu(an) {
    [document.getElementById("tab-danh-muc"), document.getElementById("menu-so-mon"),
      document.querySelector('.thanh-tren a[href="#mon-nen-thu"]')].forEach((n) => { if (n) n.hidden = an; });
  }

  document.getElementById("nam").textContent = new Date().getFullYear();
  chay("thông tin quán", dienThongTin);
  chay("về quán", dungVeQuan);
  chay("liên hệ", dungLienHe);

  // Đang tải (dòng này do JS tạo, nên tắt JS thì chỉ còn câu trong <noscript>).
  const bangMenu = document.getElementById("bang-menu");
  bangMenu.setAttribute("aria-busy", "true");
  bangMenu.replaceChildren(el("p", { class: "trang-thai-menu", role: "status" }, "Đang tải menu…"));

  // Backend chưa chạy (hoặc đang khởi động) → tự thử lại mỗi 5 giây, tối đa 2 phút.
  const THU_LAI_MS = 5000, SO_LAN_THU = 24;
  let lanThu = 0;
  function tai() {
    taiMenu().then(() => {
      anTheoMenu(false);
      chay("ảnh đầu trang", dungHero);
      chay("món nên thử", dungNenThu);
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
