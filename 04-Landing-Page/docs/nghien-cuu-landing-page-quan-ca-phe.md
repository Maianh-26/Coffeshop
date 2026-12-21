# Nghiên cứu landing page quán cà phê — nên trình bày gì, theo thứ tự nào

> Tổng hợp 11/12/2026 cho lần thiết kế lại landing page (lúc đó ở `03-Web-Admin/landing/`, nay là project `04-Landing-Page/`). Nguồn ở cuối file. Phần lớn số liệu đến từ các công ty bán website / phần mềm nhà hàng (Owner.com, Toast, Square, Menufy…), nên chỉ coi là **xu hướng**, không phải nghiên cứu khoa học.

## 1. Khách mở trang của quán để làm gì

| Khách cần biết | Số liệu tham khảo | Ý nghĩa với trang |
|---|---|---|
| **Menu** | 80% vào trang chủ yếu để xem menu; 75% muốn menu xem được ngay trên web (không phải file PDF) — Owner.com, khảo sát 1.300 khách | Menu là khối chính, đặt cao, có giá |
| **Ảnh món** | 84% tìm ảnh món; 61% coi ảnh món là tính năng quan trọng nhất — Owner.com (khảo sát cũ hơn của MMR: 45%) | Mỗi món một ảnh thật, không dùng hình minh họa thay ảnh |
| **Giờ mở cửa, địa chỉ, chỉ đường** | 83% dùng điện thoại để tra đường và giờ mở cửa; 59% từng bỏ đi vì không tìm thấy menu / giờ / cách đặt — Menufy | Giờ và địa chỉ nằm ngay màn hình đầu và ở khối "Ghé quán", có nút chỉ đường |
| **Liên hệ** | Mục được bấm nhiều nhất: địa chỉ, số điện thoại, menu — KaTom | Số điện thoại bấm gọi được (`tel:`) |
| **Ưu đãi, đánh giá** | 74% tìm ưu đãi, 74% tìm đánh giá — Owner.com | Hiện giá khuyến mãi ngay trên thẻ món (đã có từ API). Đánh giá: quán chưa có dữ liệu → **không làm**, không bịa |

Kết luận: khách mở trang (phần lớn trên điện thoại, quét QR hoặc từ Google Maps) để trả lời 3 câu: **có món gì, giá bao nhiêu · quán ở đâu, mấy giờ mở · đến rồi gọi món / trả tiền thế nào**. Mọi thứ không trả lời 3 câu này là phụ.

## 2. Các mẫu đã xem — điểm làm chúng khác nhau

| Quán | Điểm riêng |
|---|---|
| The Kettle Black (Melbourne) | Ảnh đen trắng chính tòa nhà của quán làm hero, chữ mảnh, một nút duy nhất |
| Kaffeine (London) | Giờ mở cửa của 2 chi nhánh nằm ngay màn hình đầu |
| Cafe Gandolfi (Glasgow) | Một màu chủ đạo xanh rừng, "EST 1979" đứng đầu, ảnh món chụp từ trên xuống |
| Lemon Jelly Cafe (Dublin) | Thanh màu vàng chanh, 4 nút: Menu · Đặt món · Phiếu quà · Ghé quán |
| Breka Bakery (Vancouver) | Tranh vẽ nội thất thay ảnh, tông nâu kem |
| The Loveless Cafe (Nashville) | Khung kẻ caro đỏ trắng, "since 1951", ảnh các món bán chạy |
| Stumptown, Single O, Notes | Ảnh sản phẩm làm chủ, nút hành động rõ |

Điểm chung của mẫu tốt: **một bản sắc rõ lấy từ chính quán** (tòa nhà, bảng hiệu, màu thương hiệu, năm thành lập), **ảnh thật**, **một hành động chính**, **giờ + địa chỉ dễ thấy**. Không mẫu nào dựa vào câu văn hoa mỹ.

## 3. Thứ tự khối nên có (một trang)

1. **Đầu trang** — tên quán + quán bán gì (1 dòng cụ thể), giờ mở cửa + địa chỉ ngắn, nút **Xem menu** (và **Chỉ đường** khi có link bản đồ), ảnh món thật của quán.
2. **Menu** — theo danh mục, ảnh + tên + giá, size, topping, giá khuyến mãi, món tạm hết. Đây là khối dài nhất.
3. **Ghé quán** — địa chỉ (link bản đồ), giờ mở cửa, điện thoại, Facebook; cách gọi món và trả tiền tại quán (là một quy trình thật nên được đánh số).
4. **Chân trang** — tên quán, năm.

Các khối **bỏ** so với bản trước (lý do: không trả lời câu hỏi nào của khách, hoặc lặp):
- Câu tiêu đề "Ngồi xuống, nhâm nhi một ly thật ngon" → thay bằng nói thẳng quán bán gì.
- Khối "Món nên thử" riêng (lặp lại món trong menu) → gộp thành ảnh món nổi bật ở đầu trang, có tên + giá.
- Đoạn văn "Về quán" chung chung + ảnh "về quán" thực chất là ảnh một ly cà phê → bỏ. Giữ lại phần có ích: gọi món trên tablet, trả tiền mặt / QR.
- Ghi chú "Giá có thể thay đổi…" → menu nay lấy trực tiếp từ hệ thống, không cần.
- Phụ đề "Món trà sữa, trà trái cây có size M và L" → size đã ghi trên từng thẻ món.
- Câu giữ chỗ "Địa chỉ, giờ mở cửa và số điện thoại của quán sẽ có ở đây." → không hiện câu giữ chỗ cho khách; mục nào trống thì ẩn.

## 4. Vì sao bản trước bị thấy "quá AI"

Bản trước rơi đúng vào mẫu mặc định mà các công cụ AI hay tạo: nền kem + tiêu đề serif mềm + khối hình vòm + bóng mờ dưới mọi thẻ + chữ hoa giãn cách trên mọi nhãn + đốm màu gradient trang trí. Những thứ này không lấy từ quán nào cụ thể nên trông như trang của bất kỳ ai.

Hướng mới lấy chất liệu từ **quán cà phê Việt**: bảng hiệu sơn tay (chữ đậm, nền xanh, chữ vàng), menu dán tường (tên món — giá thẳng hàng), ảnh món thật. Chi tiết token ở `thiet-ke-landing-page.md`.

## Nguồn

- [Owner.com — 6 Ways Guests Judge Your Restaurant’s Website](https://www.owner.com/blog/restaurant-website-design)
- [Zarla — Cafe website inspiration](https://www.zarla.com/inspiration/cafe)
- [Toast — Best cafe websites](https://pos.toasttab.com/blog/on-the-line/best-cafe-websites)
- [Menufy — 5 Things Costing Your Restaurant Orders](https://restaurant.menufy.com/article/5-things-costing-your-restaurant-orders)
- [KaTom — Building Better Restaurant Websites](https://www.katom.com/blog/better-restaurant-websites/)
- [Square — 7 Features of Successful Restaurant Websites](https://squareup.com/us/en/townsquare/restaurant-website-tips)
- [DoorDash — Restaurant Home Page: What to Include](https://merchants.doordash.com/en-us/blog/restaurant-homepage)
- [GloriaFood — Restaurant landing page](https://www.gloriafood.com/restaurant-landing-page)
- [HubSpot — Coffee shop websites](https://blog.hubspot.com/website/coffee-shops-websites)
- [My Codeless Website — Coffee shop websites](https://mycodelesswebsite.com/coffee-shop-websites/)
- [Colorlib — Coffee shop websites](https://colorlib.com/wp/coffee-shop-websites/)
