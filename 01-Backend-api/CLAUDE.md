# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Ngôn ngữ

**Mọi thông tin và câu trả lời trả về đều phải trả lời bằng tiếng Việt.**

## Repo layout & git workflow

This folder is the backend part of the team monorepo `https://github.com/Maianh-26/Coffeshop.git` (`01-Backend-api/`, `02-Flutter-Tablet/`, `03-Web-Admin/`). The local clone uses **sparse-checkout (cone)** so only `01-Backend-api/` (plus root files) exists on disk — other folders are hidden, not deleted, and commits never touch them.

- Never move backend files out of `01-Backend-api/` or recreate them at the repo root; commits must use paths `01-Backend-api/...`. A local `pre-commit` hook blocks commits on `main` and commits when the backend sits at the root; a `pre-push` hook blocks pushing to `main`.
- Work on branch `API-HIHI`; integrate via Pull Request `API-HIHI` → `main`.
- Daily: `git pull origin main` → code/test → `git add 01-Backend-api` → commit → `git push` → PR.
- To see other parts temporarily: `git sparse-checkout disable`; to go back: `git sparse-checkout set 01-Backend-api`.
- Machine-specific settings (connection string) go in **user-secrets**, not `appsettings.json`, to avoid conflicts between teammates' SQL Server instances (`.` vs `.\SQLEXPRESS`):
  `dotnet user-secrets set "ConnectionStrings:QuanCaPheDB" "Server=.;Database=QuanCaPheDB;Trusted_Connection=True;TrustServerCertificate=True"`

## Overview

ASP.NET Core 8 Web API for a coffee shop ordering system (customer tablet ordering, staff POS, owner admin). SQL Server database `QuanCaPheDB`, EF Core, JWT auth. All identifiers, routes, JSON fields, and messages are in Vietnamese (no diacritics in code). README.md (Vietnamese) has full setup steps, endpoint table, and sample JSON.

## Commands

Run from `01-Backend-api/`:

```powershell
dotnet build
dotnet run                      # http://localhost:3000 — Swagger UI at /docs, health at /api/v1/health

# Create/recreate the DB with schema + sample data (DROPS and recreates QuanCaPheDB). -I is required (QUOTED_IDENTIFIER for filtered indexes)
sqlcmd -S . -E -C -I -i database\CoffeeShopDB_Final.sql
```

- No test project exists. Manual testing is done with `CoffeeShop.Api.http` (REST Client; paste tokens into `@tokenQL` / `@tokenNV`) or Swagger `/docs`.
- Sample accounts (in `CoffeeShopDB_Final.sql`; `SeedData.cs` creates the same ones only when `NguoiDung` is empty and `SeedSampleData` is true): `quanly` / `QuanLy@123` (QuanLy role), `nhanvien` / `NhanVien@123` (NhanVien role).
- Port 3000 is set in both `appsettings.json` (`Urls`) and `launchSettings.json`, and `servers.url` in `openapi.yaml` must match.

## Architecture

**API-first: `openapi/openapi.yaml` is the source of truth.** Swagger UI serves that file directly (`/openapi.yaml`); nothing is generated from code. When adding/changing an endpoint, the order is: edit `openapi.yaml` → DTOs in `Dtos/Dtos.cs` matching the schema → Service + Controller → add a sample to `CoffeeShop.Api.http`. Keep all four in sync — the Flutter tablet and Web Admin teams build against `openapi.yaml`.

**Database-first.** The schema and sample data are owned by `database/CoffeeShopDB_Final.sql` (the team's single DB script since 04/12/2026; tables, constraints, the stored procedures `sp_ThanhToan`, `sp_BatDauPhaVaTruKho`, and the sample menu / kho / accounts). It is an SSMS-style "Generate Scripts" file (schema + data, UTF-16): after a schema / data change, apply the patch to a DB built from it and regenerate the whole file, keeping its header (database create / options, no `OPTIMIZED_LOCKING` — SQL Server 2022 rejects it). `Data/AppDbContext.cs` only maps entities to existing tables — no EF migrations, no `EnsureCreated`. Every change also gets a standalone, re-runnable patch script in `database/` for existing DBs (`<NoiDung>_<yyyyMMdd>.sql`, e.g. `PhanLoaiKho_20261207.sql`), then mirror it in `Data/Entities.cs` and `AppDbContext`. A DB created from the 04/12 Final needs, in order: `DoiMDSangM_20261207` → `LoaiMonTheoDanhMuc_20261203` → `MotQuanLy_20261206` → `LoHangHanDung_20261206` → `GanKhoBanhTopping_20261207` → `PhanLoaiKho_20261207` → `XoaDuLieu_20261208` → `BoBangTongHop_20261209` → `KhoKgLit_20261210`. Note entity names differ from table names in places (e.g. entity `Mon` → table `TenMon`).

**Luật CSDL bắt buộc (chủ dự án chốt 07/12/2026):**
- Mọi cập nhật CSDL từ nay phải theo `database/CoffeeShopDB_Final.sql`. Đây là file CSDL gốc duy nhất của dự án.
- **Không tạo thêm file SQL gốc nào khác** có phần tạo bảng / tạo lại toàn bộ cấu trúc, kiểu như một file cấu hình CSDL thứ hai. Lý do: để tránh cấu hình sai, hoặc các file lệch nhau như `QuanCaPheDB.sql` trước đây.
- **Mọi việc sửa hoặc thêm vào SQL phải hỏi người dùng trước khi làm.** Điều này gồm bảng, cột, ràng buộc, index, view, thủ tục, dữ liệu mẫu, bản vá `<NoiDung>_<yyyyMMdd>.sql`, và việc xuất lại `CoffeeShopDB_Final.sql`. Khi hỏi, nêu rõ sẽ đổi gì, vì sao, và ảnh hưởng gì. Chỉ làm sau khi được đồng ý.

**Indexed view for reports (since 01/12/2026, `database/ToiUuDuLieuLon_20261201.sql`).** `vw_BC_DoanhThuGio` holds paid-order count + money per payment day / hour / method, maintained by SQL Server on every write to `DonHang`; `BaoCaoController` reads whole days from it (`Common/KhoangBaoCao` splits a range into whole days + partial edges read from `DonHang`). Rules: (1) sessions writing `DonHang` need `QUOTED_IDENTIFIER`, `ANSI_NULLS`, `ANSI_WARNINGS` ON — EF/SqlClient already does, `sqlcmd` needs `-I`; (2) reads must use `WITH (NOEXPAND)`; (3) never `ALTER VIEW` it (drops its index); (4) **do not add indexed views that JOIN `ChiTietDonHang` / `ChiTietDonHang_Topping`** — tried 01/12/2026: maintaining them made each payment scan the whole detail table (7–30 s), even with `OPTION (LOOP JOIN)`. **No summary tables for dish sales** (owner 09/12/2026, patch `database/BoBangTongHop_20261209.sql`): `BC_MonNgay` / `BC_ToppingNgay` (02/12/2026) were dropped to keep the schema normalized — `MonBanChay` aggregates `ChiTietDonHang` / `ChiTietMon` / `ChiTietDonHang_Topping` directly; the topping best-seller report was removed. `Common/RecompileInterceptor` adds `OPTION (RECOMPILE)` to queries tagged `.TagWith(RecompileInterceptor.Tag)` (first tag) — used where one SQL text runs over very different date ranges.

**Layers:**
- `Controllers/` — thin; route prefix `api/v1/<kebab-case>`. Authorization via `[AllowAnonymous]` (customer tablet endpoints) or `[Authorize(Roles = VaiTros.QuanLy)]` / `[Authorize(Roles = VaiTros.TatCa)]` (staff + manager). Current user id from `User.MaNguoiDung()` (`Common/Security.cs`; claims are not remapped — `role`/`name` claim types).
- `Services/` — business logic: `MenuService` (menu with computed promo price/availability), `DonHangService` (ordering, payment, cancel), `KhoService` (inventory transactions + depletion forecast).
- `Common/Mapping.cs` — entity → DTO extension methods; also holds derived business rules (`GiaSauGiam`, `DuNguyenLieu`, `coTheBan`). These `ToDto` methods expect specific navigation properties to be `Include`d (documented in their comments) — missing an Include silently produces wrong availability/prices.
- DTOs are C# records in a single file, `Dtos/Dtos.cs`. JSON field names are camelCase of the DB column names (`MaTenMon` → `maTenMon`).

**Error contract.** Every error response is `{ "error": { "code", "message", "details" } }`. Throw `ApiException` (factory helpers: `BadRequest`, `NotFound`, `Conflict`, `Unprocessable(code, …)`) from services; `ErrorHandlingMiddleware` serializes it. It also maps unique-constraint `DbUpdateException` → 409, model validation → 400 `VALIDATION_ERROR`, JWT challenge/forbid → 401/403, unknown routes → 404. Unknown JSON properties in request bodies are rejected (`UnmappedMemberHandling.Disallow`) to mirror `additionalProperties: false`.

**Key business rules** (see README §5 for full table):
- Promo price: dishes are picked into promotions via the join table `KhuyenMai_Mon` (a dish can be in several promotions on different dates; `Mon.KhuyenMaiTai(now)` = the one whose date range contains now); applied all day when today is in that promotion's date range (golden hours were dropped 29/11/2026); the discounted unit price is snapshotted into `ChiTietDonHang` at order time.
- **Everything sold is tied to stock** (owner 07/12/2026, patch `database/GanKhoBanhTopping_20261207.sql`): drinks have recipes; `BAN_SAN` dishes (bánh) must have exactly 1 recipe row with `LuongSuDung = 1` (the cake's own kho item); a topping has exactly 1 row (its kho item + fixed amount per add). No recipe → not sellable (`Mapping.DuNguyenLieu` false, ordering → 422 `MON_HET_HANG` / `TOPPING_HET_HANG`).
- **Kho item types** (07/12/2026, patch `database/PhanLoaiKho_20261207.sql`): `NguyenLieu.LoaiHang` = `PHA_CHE` (drink recipes + topping portions; kho in kg · lít · quả, recipes in gam / ml) | `BAN_SAN` (bánh, only for `BAN_SAN` dishes). `MenuService.KiemTraCongThuc(…, loaiHang)` → 422 `NGUYEN_LIEU_SAI_LOAI`; changing a category's kind / moving a dish drops recipes of the wrong type; changing the type of an item used in any recipe → 409.
- **Available stock** (`Services/TonDungDuoc.TinhTonDungDuoc`, owner 07/12/2026) = in-date lot stock − amounts reserved by waiting orders (created today, not cancelled, still WAITING, not yet deducted; older ones release automatically). Menu availability (`coTheBan` / `duNguyenLieu`) and ordering (`DonHangService.TimThieu`, 422 `HET_NGUYEN_LIEU` with `conTon` = available) both use it; the preparing-time procedure checks in-date stock only. Two orders placed in the same instant can both pass (no lock).
- Stock is deducted when an order starts preparing (owner Q3, 30/11/2026): `PUT don-hang/{id}/trang-thai-phuc-vu` → PREPARING calls `EXEC sp_BatDauPhaVaTruKho` (conditional status update + conditional stock deduction + `LichSuKho` rows `TieuHaoTheoDon` in one transaction; shortage → error 50001 → 422 `HET_NGUYEN_LIEU` with details; an order already deducted under the old rule is not deducted again; `CHECK (SoLuongTon >= 0)`). Payment calls `EXEC sp_ThanhToan @MaDonHang, @MaNguoiThu, @PhuongThucThanhToan` (conditional `UPDATE … WHERE TrangThaiThanhToan = 'PENDING'` + `@@ROWCOUNT`; no stock change) and returns low-stock warnings. SERVED requires PAID; served orders cannot be cancelled; cancelling a WAITING order that was already deducted (paid under the old rule) returns the stock with `LichSuKho` rows `HoanKhoHuyDon`; only WAITING unpaid orders can be edited. Conditional single-row updates go through `DonHangService.CapNhatCoDieuKien` (0 rows → 409). Procedures raise user-facing errors with `THROW 50000/50001`; other SQL errors become 500.
- **Stock is managed by lots** (owner 06/12/2026, patch `database/LoHangHanDung_20261206.sql`): `LoNguyenLieu` (one lot per nhập kho, `HanSuDung` required except "Tồn đầu kỳ" / legacy return lots); invariant `NguyenLieu.SoLuongTon = SUM(LoNguyenLieu.SoLuongCon)` — every stock write updates both in one transaction, and `LichSuKho.MaLo` records the lot. `sp_BatDauPhaVaTruKho` deducts FEFO (no-expiry lots first, then earliest `HanSuDung`), skipping expired lots; xuất hủy picks no lot (expired lots first, then nearest expiry; one `XuatHuy` row per lot touched) and requires `ghiChu`; nhập / xuất hủy on a stopped ingredient → 409. Re-running `TruKhoLucPha_20261130.sql` overwrites the procedure — re-run the lot patch afterwards.
- **Kho units kg / lít** (owner 10/12/2026, patch `database/KhoKgLit_20261210.sql`): `NguyenLieu.DonViTinh` ∈ kg · lít · cái · quả (CHECK + `DonViKhos`), every stock quantity is `DECIMAL(12,3)`; recipes (`CongThucMon.LuongSuDung`) stay whole gam / ml. Computed columns `HeSoCongThuc` (kg, lít → 1000) and `DonViCongThuc` (kg → gam, lít → ml). Conversion happens only in `sp_BatDauPhaVaTruKho` (÷ hệ số) and `TonDungDuoc` (× hệ số → recipe units, so `DuNguyenLieu` / `TimThieu` compare in gam / ml and `HET_NGUYEN_LIEU` details are in recipe units).
- Only ONE `QuanLy` account (owner 06/12/2026): `NguoiDungController` 409s creating / promoting to QuanLy and editing / deleting another QuanLy; filtered unique index `UX_NguoiDung_MotQuanLy` (patch `database/MotQuanLy_20261206.sql`).
- **Delete (process 08/12/2026, `03-Web-Admin/docs/quy-trinh-nghiep-vu-chuan.md`, patch `database/XoaDuLieu_20261208.sql`):** `DELETE mon | topping | danh-muc | nguyen-lieu` makes the row disappear everywhere — never-used rows are removed, rows referenced by old orders / stock history get `DaXoa = 1`. EF global query filters (`HasQueryFilter(!DaXoa)`) hide them; reports and stock history use `IgnoreQueryFilters()` to keep names. Blocked (409): dish / topping in an unfinished order (`XoaDuLieu.DonChuaXong`), category with dishes, ingredient still in a recipe. Stopping temporarily = `NgungBan` / `DangSuDung` via PATCH/PUT.
- **BAN_SAN dishes (bánh) are sold-as-is items:** `POST/PATCH mon` ignore `congThuc` for them and link the dish to its own `BAN_SAN` kho item (same name, unit "cái", created automatically — `MonController.GanHangKhoBanSan`); renaming the dish renames the item; deleting the dish deletes the item. **Names are unique** among non-deleted rows (owner 08/12/2026, checked in code, no DB index): dish names (`MonController.KiemTraTrungTen`) and kho item names (`KhoController.KiemTraTrungTen`, also when a bánh creates / renames its item) → 409; comparison follows the DB collation (case-insensitive, accent-sensitive). Moving a dish between a BAN_SAN and a drink category → 409; changing a category's `kieuMon` while it has dishes → 409.
- `CongThucMon` uses filtered unique indexes (not UNIQUE constraints) because a row references either a dish-size or a topping, with the other column NULL.
