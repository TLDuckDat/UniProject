# Báo cáo sáng – phiên 2 và phiên 3 (chạy tự động không giám sát)

Ngày 18/11/2026. Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` (mục «KẾ HOẠCH CHẠY TỰ ĐỘNG – PHIÊN 2», «Vấn đề mở», «Nợ kỹ thuật»).

## 1. Trạng thái theo kế hoạch

| Mục | Trạng thái | Commit | Ghi chú |
|---|---|---|---|
| P2.1a Đẩy xét theo lượt | **Xong** | `ef084ce` | Lưu thời điểm, người đẩy, danh sách SV; SV đã đẩy được đánh dấu; đẩy lại cần xác nhận; không đổi trạng thái |
| P2.1b Khung đơn nhiều bước | **Xong** | `32bf6b3` | `CauHinhLuongDon` có số bước, vai trò và phạm vi từng bước |
| P2.1c Quyết định Nháp → Ban hành | **Xong** (backend + giao diện) | `0a12c4e`, `1609f06` | Giao diện PĐT ở `1609f06` (mục 1.1) |
| P2.2 Spec trang chấm điểm (12.8) | **Xong** | `c885183` | Cờ E09 trong payload, chặn lưu khi chưa có điểm, nút xuất Excel đúng đợt |
| P2.3 Đơn cũ sang khung chung | **Một phần** | `069da63` | C03, C04, C05 đi qua khung chung. Chưa chuyển: đổi GVHD/đề tài, hoãn bảo vệ, vắng, khiếu nại, phúc khảo (chờ BA) |
| P2.4 Gắn đối tượng, điều chỉnh | **Xong** (backend + giao diện) | `71440c8`, `1609f06` | Gắn/bỏ đối tượng khi còn nháp; điều chỉnh từ QĐ đã ban hành |
| P2.5 Thư viện, hồ sơ của tôi, báo cáo Excel (13.8, 14.3) | **Xong** | `589dfc2` | Hàng đợi tiếp nhận bản cuối; dòng thời gian hồ sơ; bốn nút báo cáo Excel |
| P2.6a Giới hạn tải tệp (15.4) | **Xong** | `88673d4` | Quyển 100 MB, tệp khác 20 MB (Khoa đã xác nhận, mục 5). **IIS chưa kiểm trên máy thật** |
| P2.6b Kiểm Linux (15.4) | **Một phần** | `a3fb601` | Web và Domain xanh trong container Linux. **Bộ tích hợp chưa chạy trong container Linux** |
| P2.7 E2E trình duyệt (15.1) | **Một phần** | `a3fb601`, `5b7f553` | 6/6 test đạt. **Còn thiếu trọn luồng một đợt và luồng làm lại** |
| P2.8 Hiệu năng (15.3) | **Đo xong** | `c828e97`, `7d8d3f2`, `85d3dc4`, `ca55a91` | Xét giao ĐẠT; xét bảo vệ CHƯA ĐẠT (dừng tối ưu, mục 3) |
| P2.9 Hướng dẫn theo vai trò (15.5) | **Một phần** | `ca55a91` và trước | `docs/HUONG-DAN-SU-DUNG.md` theo vai trò; màn hình chưa có ghi «(chưa có)» |
| P2.10 Báo cáo này | **Xong** | (commit cuối phiên) | |

Commit phiên 3 (theo thứ tự): `7d8d3f2` xét giao theo lô (P3.1) → `85d3dc4` xét bảo vệ theo lô + lọc quyết định (P3.2) → `1609f06` giao diện quyết định PĐT (P3.3) → `ca55a91` đo hiệu năng lần 3 (P3.4) → `9d5189c` npm audit fix + ECharts 6.1.0 → `5b7f553` E2E quyết định.

Commit phiên 2 (trước đó): `91bc13e` → `ef084ce` → `32bf6b3` → `0a12c4e` → `c885183` → `069da63` → `71440c8` → `589dfc2` → `88673d4` → `c828e97` → `a3fb601` → `3629283`.

### 1.1 Giao diện quyết định (13.5, PĐT)

Trang `/quan-ly-pdt/quyet-dinh`: lọc theo loại và trạng thái; tạo nháp; trang chi tiết `/quan-ly-pdt/quyet-dinh/{id}` để sửa nháp, gắn bản scan (PDF/DOCX, 20 MB), thêm hoặc bỏ đối tượng (SV trong đợt, hội đồng), nút **Ban hành** (cần số và scan; hộp xác nhận «sau khi ban hành sẽ khóa dữ liệu»), và **tạo quyết định điều chỉnh** từ QĐ đã ban hành. Test: FE `quyet-dinh-danh-sach.page.spec.ts` (4) và `quyet-dinh-chi-tiet.page.spec.ts` (10); E2E `quyet-dinh.e2e.ts` (2). Ban hành chưa được bấm trong E2E vì khóa dữ liệu dev.

## 2. Test hiện tại (lần gate gần nhất, 18/11/2026)

- `dotnet build Upm.sln`: exit 0.
- `dotnet test Upm.sln`: exit 0. **Domain 437/437** (1 s); **Integration 265/265** (10 phút 30 giây, SQL Server trong Testcontainers).
- Web: `npm run lint` exit 0; `npm run build` exit 0; `npm test` **36 file / 153 test** đạt; `npx prettier --check` exit 0 cho file E2E.
- E2E: `npm run e2e` **6/6** đạt (`PW_CHROMIUM_PATH` trỏ Chromium 1243 đã cache; API dev trên 5080, CSDL dev trong Docker).
- `scripts\check-licenses.cmd`: exit 0 (150 gói NuGet, 616 gói npm, runtime và dev). Chạy sau `9d5189c`; `5b7f553` không đổi gói.
- Linux (container, đo ở P2.6b): web 34/34 file, 139/139 test; Domain 437/437. Chưa đo lại sau phiên 3.

## 3. Số đo hiệu năng (15.3)

**Cấu hình máy đo:** Windows 10 Pro 10.0.19045, 16 CPU, 31 GB RAM; SQL Server 2022 trong Docker Desktop (container `upm-sqlserver`); .NET 10 cấu hình Release; đo ngày 18/11/2026. Harness: `tests/Upm.Perf.Tests`, ngoài solution, 5.000 SV.

| Bước | Thời gian | Ghi chú |
|---|---|---|
| Khởi động API + migrate + seed mẫu | 31,3 s | |
| Nhập SV 5.000 dòng: xem trước / ghi | 26,5 s / 43,1 s | hợp lệ 5.000 |
| Nhập điểm 65.000 dòng: xem trước / ghi | 297,4 s / 489,7 s | hợp lệ 65.000, khoảng 13 phút |
| Nhập tiến độ 5.000 dòng: xem trước / ghi | 11,6 s / 26,9 s | |
| Thêm hồ sơ theo lọc khóa 65 | 7,8 s | 5.012 hồ sơ |
| **Job xét giao, 5.012 hồ sơ (lô 500)** | **35,3 s** | **ĐẠT** (mục tiêu < 120 s) |
| **Job xét bảo vệ, 5.008 hồ sơ (lô 500)** | **292,3 s** | **CHƯA ĐẠT** (mục tiêu < 120 s; trên 180 s nên dừng tối ưu theo quy tắc) |
| Danh sách hồ sơ trong đợt (50 dòng) | 53 ms (trung vị) | ĐẠT |
| Tìm hồ sơ | 60 ms | ĐẠT |
| Danh sách khiếu nại | 11 ms | ĐẠT |
| Hộp đơn chờ xử lý | 16 ms | ĐẠT |

Lịch sử xét giao: 339 s khi xét từng hồ sơ (phiên 2) → 35,3 s khi xét theo lô 500 (P3.1). Xét bảo vệ: sau khi theo lô (P3.2) vẫn 292 s.

**Điểm nghẽn xét bảo vệ (đã đo, 300 hồ sơ, log SQL bật):** khoảng 15,8 lệnh SQL mỗi hồ sơ, tổng 13,2 s thời gian SQL; khoảng 79% nằm ở truy vấn đọc bằng chứng của `WorkflowRepository.LayBangChungAsync` mỗi lần chuyển trạng thái (khoảng 12 truy vấn mỗi hồ sơ). Xét giao không gặp vì hồ sơ đủ điều kiện không chuyển trạng thái. Chi tiết và hướng sửa: `docs/PROGRESS.md`, «Vấn đề mở».

## 4. Vấn đề mở (cần bạn xem)

1. **[15.3] Xét bảo vệ 292 s cho 5.008 hồ sơ, mục tiêu 120 s.** Đã áp kỹ thuật lô và vẫn trên 180 s, nên dừng tối ưu theo quy tắc. Cần chọn một trong hai hướng (thay đổi kiến trúc workflow, chưa làm): (a) nạp bằng chứng cho cả lô một lần rồi truyền vào `Transition()` qua overload nhận dữ liệu đã nạp; (b) chuyển trạng thái theo lô có savepoint cho từng hồ sơ.
2. **[15.3] Nhập điểm 65.000 dòng khoảng 13 phút.** Tra cứu SV và học phần từng dòng; nên gom theo lô.
3. **[15.4] IIS chưa kiểm trên máy thật.** Cần kiểm 413 khi vượt Content-Length, 404.13 trả `tep-qua-lon.json`, và `IISServerOptions`.
4. **[15.4] Bộ tích hợp chưa chạy trong container Linux** (cần Docker socket và cấu hình Testcontainers). Tích hợp xanh 265/265 trên Windows.
5. **[15.4] Thiếu giao diện nộp bản cuối (13.1).** Endpoint `POST …/ban-cuoi` có sẵn; FE chưa có thao tác nộp.
6. **[15.1] E2E chưa có trọn luồng một đợt và luồng làm lại.** Hiện có 6 test (luồng theo vai trò, quyết định).
7. **[15.1] npm audit (xem mục 4.6)**: runtime 0; dev 37.
8. **Quyết định (13.4, 13.5, 13.2)** chưa chốt: xem mục 5.

### 4.6 Npm audit: danh sách còn lại (dev-only)

Đã làm: `echarts` 6.0.0 → 6.1.0 (ghim chính xác, runtime, Apache-2.0); `npm audit fix` không `--force`. Kết quả: `npm audit --omit=dev` = **0**. Toàn bộ 37 cảnh báo còn lại đều ở **dev** (công cụ build, lint, test, dev server); không đi vào bundle chạy trên máy người dùng.

Không nâng vì: (i) gợi ý fix là **major** (hạ hoặc nâng lớn), theo quy tắc không nâng major; (ii) **chưa có bản vá** trong dải semver của gói đang dùng; (iii) kết quả audit **mâu thuẫn** (typescript-eslint).

| Nhóm | Gói | Mức độ | Phạm vi | Lý do chưa nâng |
|---|---|---|---|---|
| Angular CLI / devkit | `@angular/cli` (trực tiếp) | high | dev | Gợi ý fix là `@angular/cli@16` (hạ major). Không nâng major. |
| | `@angular/build` (trực tiếp) | high | dev | Không có bản vá trong dải. |
| | `@angular-devkit/architect`, `@angular-devkit/core`, `@angular-devkit/schematics`, `@schematics/angular`, `@parcel/watcher`, `@npmcli/run-script`, `node-gyp`, `picomatch`, `tinyglobby` | high | dev | Phụ thuộc gián tiếp của `@angular/cli`; gợi ý fix đi qua `@angular/cli@16` (major). |
| | `angular-eslint` (trực tiếp), `@angular-eslint/builder`, `@angular-eslint/schematics` | high | dev | Gợi ý fix là `angular-eslint@18` (major). |
| | `@npmcli/package-json`, `@sigstore/sign`, `@sigstore/tuf`, `@tufjs/models`, `cacache`, `glob`, `ignore-walk`, `make-fetch-happen`, `minimatch`, `npm-packlist`, `npm-registry-fetch`, `pacote`, `sigstore`, `tuf-js` | moderate | dev | Phụ thuộc gián tiếp của `@angular/cli`; gợi ý fix đi qua `@angular/cli@16` (major). |
| Lint TypeScript | `typescript-eslint` (trực tiếp) | moderate | dev | Với 8.59.2 npm báo dải ≤ 8.72.2, gợi ý 8.73.0 (không major). **Thử 8.73.0: npm báo high** (dải ≥ 8.47.1-alpha.0, gợi ý hạ về 8.47.0). Hai kết quả mâu thuẫn, giữ 8.59.2. Cần đối chiếu advisory gốc. |
| | `@typescript-eslint/typescript-estree`, `@typescript-eslint/utils` | high | dev | Phụ thuộc của `typescript-eslint`; cùng kết luận trên. |
| | `@typescript-eslint/eslint-plugin`, `@typescript-eslint/parser`, `@typescript-eslint/type-utils` | moderate | dev | Phụ thuộc của `typescript-eslint`; cùng kết luận trên. |
| Test và dev server | `vitest` (trực tiếp) | high | dev | Dải ≥ 3.1.2, không có bản vá trong dải hiện dùng (4.x). Chỉ dùng khi chạy test. |
| | `vite` | high | dev | Dải ≥ 6.3.0-beta.0, không có bản vá trong dải. Chỉ dev server, không có trong bản build. |
| | `fdir` | high | dev | Dải ≥ 5.2.1, không có bản vá trong dải. Phụ thuộc của công cụ test. |

Việc tiếp theo cho nhóm này (không làm trong phiên này): nâng Node.js lên ≥ 22.22.3 rồi nâng Angular 22 + NG-ZORRO 22 theo kế hoạch (`docs/PROGRESS.md`, «Việc dời sang Phần 15»); khi có bản vá trong dải cho `vitest`, `vite`, `fdir`, `@angular/build` thì nâng theo bước riêng.

## 5. Quyết định tạm

**Đã chốt:**
- **Giới hạn tải tệp (Khoa xác nhận):** quyển ĐATN 100 MB (gồm BanSuaSauBV), tệp khác 20 MB.
- **Nút «Đẩy xét» (BA xác nhận):** chỉ xuất Excel và ghi lượt đẩy; không đổi trạng thái hồ sơ.
- **Khung đơn (BA):** C03 tạm dừng: Phòng ĐT duyệt, hạn 7 ngày.

**Còn mở, chờ BA hoặc Khoa:**
- **[13.4] Đơn cũ (đổi GVHD, đổi đề tài, hoãn bảo vệ, vắng, khiếu nại, phúc khảo)** chưa chuyển sang khung chung; cần cấu hình bước duyệt từng loại.
- **[13.5] Quyết định tạo ở trạng thái đã ban hành (`DaKhoaDuLieu = true`)** khi tạo qua API với số; giao diện PĐT tạo nháp trước, ban hành sau. Cần xác nhận quy trình này.
- **[13.2] G05 hạ hạng** chờ quy chế UTC-2026; RuleSet K67+ chờ quy chế.
- **K66** tạm dùng RuleSet UTC-2021 (câu hỏi O2).
- **[14.2] Dashboard** Lãnh đạo Khoa, Trưởng BM: chưa làm.

## 6. Nợ chưa làm (chi tiết trong PROGRESS «Nợ kỹ thuật»)

- 13.4: chuyển đơn cũ; đính kèm và nhắc hạn đơn; job tự quay lại khi hết hạn tạm dừng.
- 13.6: nhiều tệp đính kèm; nhắc hạn liêm chính.
- 14.2: dashboard Lãnh đạo Khoa, Trưởng BM.
- 15.1: trọn luồng một đợt; luồng làm lại.
- 15.4: IIS thật; bộ tích hợp trong Linux; giao diện nộp bản cuối; giá trị mặc định giới hạn tải tệp ở bốn chỗ phải đổi tay đồng bộ (`TepOptions`, `appsettings.json`, script nginx, compose); sao lưu và khôi phục; HTTPS.
- Nhật ký hệ thống (AuditLog) chưa có màn hình xem.

## 7. Danh sách việc trước khi demo/triển khai

Những gì còn thiếu để chạy thật ở trường:

**Quyết định (cần người phụ trách)**
- [x] Khoa xác nhận 100 MB (quyển, gồm BanSuaSauBV) và 20 MB (tệp khác).
- [x] BA xác nhận nút «Đẩy xét» không đổi trạng thái.
- [ ] Chọn hướng tối ưu xét bảo vệ (mục 4.1): 292 s cho 5.000 hồ sơ, trên mục tiêu 120 s và trên 180 s. Quyết định trước khi chạy cho khóa lớn.
- [ ] BA cấu hình bước duyệt cho các đơn cũ (đổi GVHD, đổi đề tài, hoãn, vắng, khiếu nại, phúc khảo).
- [ ] Xác nhận quy trình tạo quyết định ở trạng thái đã ban hành (mục 5).
- [ ] Quy chế UTC-2026: G05 hạ hạng và RuleSet K67+.

**Hạ tầng và triển khai**
- [ ] Kiểm IIS trên Windows Server thật (413, 404.13, `IISServerOptions`), hoặc chốt triển khai bằng Docker Linux (`docker-compose.prod.yml`).
- [ ] Đặt `.env.prod`: mật khẩu SQL, `Jwt__SigningKey` ≥ 32 byte, `ConnectionStrings__Upm`, `PUBLIC_ORIGIN` (https), `Files__GioiHanToiDaMB`.
- [ ] Bật HTTPS và cookie `Secure` (`Jwt:RefreshCookieSecure`); kiểm `SameSite` với tên miền thật.
- [ ] Tắt tài khoản dev và mật khẩu seed; `SeedSampleData=false`; xóa dữ liệu mẫu trước khi nhập thật.
- [ ] Thay Mailpit bằng SMTP của trường; kiểm gửi thư thật.
- [ ] Sao lưu hằng đêm và thử khôi phục trên máy khác (`docs/TRIEN-KHAI.md` mục 4).
- [ ] Chạy migration có kiểm soát bằng script idempotent; không tự migrate ở production.
- [ ] Hangfire và bộ đếm đăng nhập chạy trong bộ nhớ của một instance; nếu nhiều instance cần chuyển sang phân tán.
- [ ] Đồng bộ giá trị mặc định giới hạn tải tệp ở bốn chỗ (mục 6).

**Dữ liệu**
- [ ] Nhập SV, điểm, tiến độ thật qua CSV; kiểm từng lỗi dòng trước khi xác nhận. Nhập điểm 65.000 dòng khoảng 13 phút.
- [ ] Kiểm cấu hình RuleSet cho các khóa (K64–K65 UTC-2021; K66 tạm UTC-2021; K67+ UTC-2026 chờ quy chế).

**Kiểm thử trước demo**
- [ ] Chạy `npm run e2e` và `dotnet test` trên máy demo; chạy `dotnet test tests/Upm.Perf.Tests -c Release` để có số đo trên phần cứng đó.
- [ ] Thử tay luồng một đợt đầy đủ (mở đợt → xét giao → đề tài → phân công → quyết định → quyển → đọc duyệt → bảo vệ → chốt → bản cuối) với dữ liệu thật. E2E chưa có luồng này.
- [ ] Thử luồng làm lại (PHAI_LAM_LAI → đăng ký ở đợt sau). E2E chưa có.
- [ ] Thử tải tệp sát giới hạn (100 MB và 20 MB) qua nginx và qua IIS.
- [ ] Chạy bộ tích hợp trong container Linux nếu triển khai bằng Linux.

**Tài liệu**
- [ ] Rà `docs/HUONG-DAN-SU-DUNG.md` với người dùng từng vai trò; bổ sung màn hình khi làm xong các phần «(chưa có)».

## 8. Việc cần làm khi thức dậy

1. Chọn hướng tối ưu xét bảo vệ (mục 4.1, hai hướng a/b). Đây là quyết định thiết kế, chưa làm.
2. Xác nhận quy trình quyết định tạo ở trạng thái đã ban hành (mục 5).
3. Xem các commit `7d8d3f2` … `5b7f553` và commit báo cáo cuối phiên trước khi push. Không push trong phiên này.
4. Chạy thử trên trình duyệt: quyết định (tạo nháp, gắn scan, ban hành trên dữ liệu thử), hàng đợi thư viện, hồ sơ của tôi, báo cáo Excel.
5. Kiểm IIS (mục 4.3) nếu trường dùng Windows Server.
6. Xem danh sách npm audit (mục 4.6) và đối chiếu advisory của `typescript-eslint` trước khi nâng.
