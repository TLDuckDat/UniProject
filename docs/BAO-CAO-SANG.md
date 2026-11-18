# Báo cáo sáng – phiên tự động không giám sát (cập nhật 18/11/2026)

Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` («KẾ HOẠCH CHẠY TỰ ĐỘNG – PHIÊN 2», «Quyết định thiết kế», «Vấn đề mở», «Nợ kỹ thuật»). Hướng dẫn theo vai trò: `docs/HUONG-DAN-SU-DUNG.md`. Bộ dữ liệu demo và kịch bản: `docs/DEMO.md`.

## 1. Trạng thái các mục yêu cầu

| Mục | Trạng thái | Commit | Ghi chú |
|---|---|---|---|
| 1. Hiệu năng xét giao (lô 500) | **Xong, ĐẠT** | `7d8d3f2`, `ca55a91` | 5.012 hồ sơ: **35,3 s** (mục tiêu < 120 s) |
| 1. Hiệu năng xét bảo vệ | **Quyết định: chấp nhận hiện trạng** | `881975a` | Mục tiêu harness đổi thành 360 s (lý do trong PROGRESS). Số đo **292,3 s** (5.008 hồ sơ). Hướng tối ưu để dành, KHÔNG cài đặt |
| 2. Bộ dữ liệu demo (`Seed:Demo`) | **Xong** | `b6c384f` | 1 đợt mỗi cơ sở (HN, HCM), 40 SV, đi qua service/workflow, idempotent. `docs/DEMO.md` |
| 3. E2E trình duyệt | **Một phần** | `5b7f553`, `49fd4f5` | 11/11 đạt trên CSDL demo mới. Bản cuối có giao diện (SV nộp, GVHD xác nhận). **Chưa có**: trọn luồng từ đầu bằng giao diện; luồng làm lại |
| 3. Luồng làm lại | **Chưa làm** | | API có; chưa có giao diện, không có test |
| 4. Báo cáo này | **Xong** | (commit cuối) | |
| 5. Giới hạn tải tệp (Khoa) | **Đã chốt** | (trước đó) | 100 MB quyển (gồm BanSuaSauBV), 20 MB tệp khác |
| 5. npm audit | **Xong, có phần còn lại** | `9d5189c` | Runtime (`--omit=dev`): **0**. Dev: **37** (18 moderate, 19 high), không nâng major (mục 4.6) |
| 6. Checklist còn lại (15.1, 15.5) | **Một phần** | | 15.5: hướng dẫn theo vai trò đã cập nhật (có cả bản cuối). 15.1: xem mục 3 |

### 1.1 Các commit phiên này (theo thứ tự)

`881975a` perf: mục tiêu harness xét bảo vệ 360 s → `b6c384f` bộ demo Seed:Demo → `49fd4f5` giao diện bản cuối + hàng đợi phiên bản mới nhất + E2E demo → commit tài liệu cuối phiên (PROGRESS, DEMO, PHAN-QUYEN, HUONG-DAN, báo cáo này).

Trước đó trong cùng chuỗi: `9d5189c` npm audit fix + ECharts 6.1.0, `5b7f553` E2E quyết định, `04d8a7d` báo cáo phiên 3.

## 2. Test và cổng đã chạy (lần gần nhất, 18/11/2026)

- `dotnet build Upm.sln`: exit 0.
- `dotnet test Upm.sln`: exit 0. **Domain 437/437**, **Integration 268/268** (khoảng 9 phút).
- Web: `npm run lint` exit 0; `npm test` **38 file / 162 test** đạt; `npm run build` exit 0; `prettier --check` đạt cho file mới.
- E2E trình duyệt: `npm run e2e` **11/11** đạt trên CSDL demo mới `UpmE2EV` (API `Seed:Demo=true`): 4 luồng theo vai trò, 5 luồng demo (bản cuối đến HOAN_TAT, khóa nút tiếp nhận, GVĐD đọc duyệt, PĐT chỉ đọc, SV xem hồ sơ), 2 quyết định.
- `scripts\check-licenses.cmd`: exit 0 (lần chạy gần nhất sau đổi gói; các commit sau không đổi gói).
- Cấu hình máy đo: Windows 10 Pro 10.0.19045, 16 CPU, 31 GB RAM, SQL Server 2022 trong Docker Desktop (container `upm-sqlserver`), .NET 10 Release.

## 3. Số đo hiệu năng (15.3), 5.000 SV

| Bước | Thời gian | Ghi chú |
|---|---|---|
| Nhập SV 5.000 dòng: xem trước / ghi | 26,5 s / 43,1 s | hợp lệ 5.000 |
| Nhập điểm 65.000 dòng: xem trước / ghi | 297,4 s / 489,7 s | khoảng 13 phút |
| Nhập tiến độ 5.000 dòng: xem trước / ghi | 11,6 s / 26,9 s | |
| **Job xét giao, 5.012 hồ sơ (lô 500)** | **35,3 s** | **ĐẠT** (mục tiêu < 120 s) |
| **Job xét bảo vệ, 5.008 hồ sơ (lô 500)** | **292,3 s** | Mục tiêu đổi thành 360 s theo quyết định. Điểm nghẽn: truy vấn đọc bằng chứng mỗi lần chuyển trạng thái (khoảng 79% thời gian SQL) |
| Danh sách hồ sơ trong đợt | 53 ms (trung vị) | ĐẠT (< 1 s) |

Lịch sử xét giao: 339 s khi xét từng hồ sơ → 35,3 s khi xét theo lô (`7d8d3f2`).

## 4. Vấn đề mở (cần bạn xem)

1. **CSDL dev `Upm` không dùng được cho bộ demo.** Đã seed trước đây bằng danh sách tài khoản cũ (thiếu gv002, tbm.duong.hn, sv.65hn004/005) và một lần thử `Seed:Demo` để lại đợt demo dở dang. Cần tạo lại CSDL dev (`docker compose down -v`, `docker compose up -d`). **Quyết định của bạn** vì xóa dữ liệu. E2E đã chạy trên CSDL mới `UpmE2EV` (tạo mới, không xóa CSDL nào).
2. **Luồng làm lại chưa có giao diện** (đăng ký làm lại từ PHAI_LAM_LAI, `POST …/dang-ky-lam-lai`). Chưa có E2E cho luồng này. Cần quyết định: làm màn hình này hay chấp nhận không demo.
3. **E2E từ đầu bằng giao diện chưa có**: mở đợt → xét giao → đề tài → phân công → QĐ → mốc và quyển → bảo vệ → chốt. Các bước này được kiểm qua service trong `DemoDataSeederTests` (SQL Server thật), chưa có test trình duyệt đi từ đầu.
4. **Xét bảo vệ 292 s** (mục tiêu mới 360 s). Hướng tối ưu để dành: `DATNWorkflow.Transition` nhận ngữ cảnh bằng chứng nạp sẵn theo lô. Chỉ mở lại khi quy mô hoặc mục tiêu thay đổi.
5. **Hai `UpmApiFactory` trong cùng tiến trình test làm lẫn job Hangfire.** Test demo đã chuyển vào fixture dùng chung. Nguyên nhân gốc chưa xác định sâu; kiểm tra lại nếu thêm fixture thứ hai.
6. **DA_BAO_VE không lưu lại được** trong luồng hiện tại: T17 chỉ chạy trong thao tác chốt. Hội đồng chưa chốt giữ hồ sơ ở DUOC_BAO_VE. Đây là hành vi đúng của workflow; bộ demo không ép trạng thái này.
7. **Đơn tiến độ** (xin dừng, gia hạn) của bộ demo không có màn hình duyệt của bộ môn; xử lý qua API `POST /api/v1/tien-do/don/{id}/duyet`. Đơn C03 (`DonTuTongQuat`) chưa vào bộ demo.
8. **IIS chưa kiểm trên máy thật** (413 khi vượt Content-Length, 404.13, `IISServerOptions`).
9. **Bộ tích hợp chưa chạy trong container Linux** (cần Docker socket và cấu hình Testcontainers).
10. **npm audit (dev, 37 cảnh báo)**: `@angular/cli` 16 và `angular-eslint` 18 là gợi ý fix major; `vitest`, `vite`, `fdir`, `@angular/build` chưa có bản vá trong dải. `typescript-eslint`: kết quả audit mâu thuẫn giữa 8.59.2 và 8.73.0, giữ 8.59.2. Chi tiết mục 4.6.

### 4.6 npm audit: danh sách còn lại (dev-only)

Không nâng major theo quy tắc; các gói chỉ dùng khi build, lint, test hoặc chạy dev server. Runtime (`--omit=dev`) = 0.

| Nhóm | Gói | Mức độ | Lý do chưa nâng |
|---|---|---|---|
| Angular CLI / devkit | `@angular/cli` (trực tiếp), `@angular/build` (trực tiếp), `@angular-devkit/*`, `@schematics/angular`, `@parcel/watcher`, `@npmcli/run-script`, `node-gyp`, `picomatch`, `tinyglobby` | high | Gợi ý fix là `@angular/cli@16` (hạ major). `@angular/build` không có bản vá trong dải |
| | `angular-eslint` (trực tiếp), `@angular-eslint/builder`, `@angular-eslint/schematics` | high | Gợi ý fix là `angular-eslint@18` (major) |
| | `@npmcli/package-json`, `@sigstore/sign`, `@sigstore/tuf`, `@tufjs/models`, `cacache`, `glob`, `ignore-walk`, `make-fetch-happen`, `minimatch`, `npm-packlist`, `npm-registry-fetch`, `pacote`, `sigstore`, `tuf-js` | moderate | Phụ thuộc của `@angular/cli`; fix đi qua `@angular/cli@16` (major) |
| Lint TypeScript | `typescript-eslint` (trực tiếp), `@typescript-eslint/eslint-plugin`, `parser`, `type-utils` | moderate | Với 8.59.2: dải ≤ 8.72.2, gợi ý 8.73.0. Thử 8.73.0: npm báo high (dải ≥ 8.47.1-alpha.0, gợi ý hạ về 8.47.0). Mâu thuẫn, giữ 8.59.2 |
| | `@typescript-eslint/typescript-estree`, `@typescript-eslint/utils` | high | Phụ thuộc của `typescript-eslint`, cùng kết luận |
| Test và dev server | `vitest` (trực tiếp) | high | Dải ≥ 3.1.2, chưa có bản vá trong dải đang dùng |
| | `vite`, `fdir` | high | Chưa có bản vá trong dải. Chỉ dev server và công cụ test |

Việc tiếp theo cho nhóm này: nâng Node.js lên ≥ 22.22.3 rồi nâng Angular 22 + NG-ZORRO 22 (kế hoạch trong PROGRESS), và nâng `vitest`/`vite`/`fdir`/`@angular/build` khi có bản vá.

## 5. Quyết định

**Đã chốt:**
- Giới hạn tải tệp (Khoa): quyển 100 MB (gồm BanSuaSauBV), tệp khác 20 MB.
- Nút «Đẩy xét» (BA): chỉ xuất Excel và ghi lượt đẩy; không đổi trạng thái hồ sơ.
- Khung đơn (BA): C03 tạm dừng: PĐT duyệt, hạn 7 ngày.
- Hiệu năng xét bảo vệ (người phụ trách): chấp nhận hiện trạng, mục tiêu harness 360 s, hướng tối ưu để dành.
- Bản cuối: hàng đợi GVHD và Thư viện chỉ liệt kê phiên bản mới nhất của mỗi SV (SV nộp lại thì bản cũ không còn được xác nhận).

**Còn mở, chờ BA hoặc người phụ trách:**
- Đơn cũ (đổi GVHD, đổi đề tài, hoãn bảo vệ, vắng, khiếu nại, phúc khảo) chưa chuyển sang khung chung; cần cấu hình bước duyệt từng loại.
- Quyết định tạo ở trạng thái đã ban hành (`DaKhoaDuLieu = true`) khi tạo qua API với số; giao diện PĐT tạo nháp trước, ban hành sau. Cần xác nhận quy trình.
- G05 hạ hạng và RuleSet K67+ chờ quy chế UTC-2026. K66 tạm dùng RuleSet UTC-2021 (O2).
- Dashboard Lãnh đạo Khoa, Trưởng BM (14.2): chưa làm.

## 6. Nợ chưa làm (chi tiết trong PROGRESS «Nợ kỹ thuật»)

- 13.4: chuyển đơn cũ; đính kèm và nhắc hạn đơn; job tự quay lại khi hết hạn tạm dừng.
- 13.5/13.8: luồng làm lại (đăng ký làm lại) chưa có giao diện.
- 13.6: nhiều tệp đính kèm; nhắc hạn liêm chính.
- 14.2: dashboard Lãnh đạo Khoa, Trưởng BM.
- 15.1: E2E từ đầu bằng giao diện; luồng làm lại.
- 15.4: IIS thật; bộ tích hợp trong Linux; giá trị mặc định giới hạn tải tệp ở bốn chỗ (`TepOptions`, `appsettings.json`, script nginx, compose) phải đổi tay đồng bộ; sao lưu và khôi phục; HTTPS.
- Nhật ký hệ thống (AuditLog) chưa có màn hình xem.

## 7. Danh sách việc trước khi demo/triển khai (mới nhất)

Những gì còn thiếu để chạy thật ở trường:

**Quyết định (cần người phụ trách)**
- [x] Khoa xác nhận 100 MB (quyển, gồm BanSuaSauBV) và 20 MB (tệp khác).
- [x] BA xác nhận nút «Đẩy xét» không đổi trạng thái.
- [x] Chấp nhận hiện trạng xét bảo vệ (292 s), mục tiêu harness 360 s.
- [ ] Tạo lại CSDL dev để dùng được bộ demo (mục 4.1). Quyết định xóa dữ liệu dev.
- [ ] Làm màn hình đăng ký làm lại (luồng làm lại) hoặc chấp nhận không demo (mục 4.2).
- [ ] BA cấu hình bước duyệt cho các đơn cũ (đổi GVHD, đổi đề tài, hoãn, vắng, khiếu nại, phúc khảo) và màn hình duyệt đơn tiến độ của bộ môn.
- [ ] Xác nhận quy trình tạo quyết định ở trạng thái đã ban hành (mục 5).
- [ ] Quy chế UTC-2026: G05 hạ hạng và RuleSet K67+.

**Hạ tầng và triển khai**
- [ ] Kiểm IIS trên Windows Server thật (413, 404.13, `IISServerOptions`), hoặc chốt triển khai bằng Docker Linux (`docker-compose.prod.yml`).
- [ ] Đặt `.env.prod`: mật khẩu SQL, `Jwt__SigningKey` ≥ 32 byte, `ConnectionStrings__Upm`, `PUBLIC_ORIGIN` (https), `Files__GioiHanToiDaMB`.
- [ ] Bật HTTPS và cookie `Secure` (`Jwt:RefreshCookieSecure`); kiểm `SameSite` với tên miền thật.
- [ ] Tắt tài khoản dev và mật khẩu seed; `SeedSampleData=false`, `Seed:Demo=false`; xóa dữ liệu mẫu trước khi nhập thật.
- [ ] Thay Mailpit bằng SMTP của trường; kiểm gửi thư thật.
- [ ] Sao lưu hằng đêm và thử khôi phục trên máy khác (`docs/TRIEN-KHAI.md` mục 4).
- [ ] Chạy migration có kiểm soát bằng script idempotent; không tự migrate ở production.
- [ ] Hangfire và bộ đếm đăng nhập chạy trong bộ nhớ của một instance; nếu nhiều instance cần chuyển sang phân tán.
- [ ] Đồng bộ giá trị mặc định giới hạn tải tệp ở bốn chỗ (mục 6).

**Dữ liệu**
- [ ] Nhập SV, điểm, tiến độ thật qua CSV; kiểm từng lỗi dòng trước khi xác nhận. Nhập điểm 65.000 dòng khoảng 13 phút.
- [ ] Kiểm cấu hình RuleSet cho các khóa (K64–K65 UTC-2021; K66 tạm UTC-2021; K67+ UTC-2026 chờ quy chế).

**Kiểm thử trước demo**
- [ ] Chạy `npm run e2e` trên CSDL demo mới (API `ConnectionStrings__Upm` trỏ CSDL mới, `Seed__Demo=true`); chạy `dotnet test` trên máy demo; chạy `dotnet test tests/Upm.Perf.Tests -c Release` để có số đo trên phần cứng đó.
- [ ] Thử tay luồng một đợt từ đầu bằng giao diện (mở đợt → xét giao → đề tài → phân công → quyết định → quyển → đọc duyệt → bảo vệ → chốt → bản cuối) với dữ liệu thật. E2E chưa có luồng này.
- [ ] Thử luồng làm lại (PHAI_LAM_LAI → đăng ký làm lại) khi có giao diện.
- [ ] Thử tải tệp sát giới hạn (100 MB và 20 MB) qua nginx và qua IIS.
- [ ] Chạy bộ tích hợp trong container Linux nếu triển khai bằng Linux.

**Tài liệu**
- [ ] Rà `docs/HUONG-DAN-SU-DUNG.md` với người dùng từng vai trò; rà `docs/DEMO.md` với kịch bản trình diễn.

## 8. Việc cần làm khi thức dậy

1. Quyết định tái tạo CSDL dev (mục 4.1) nếu muốn dùng bộ demo trên máy phát triển.
2. Chọn: làm giao diện luồng làm lại, hay chấp nhận không demo (mục 4.2).
3. Chọn hướng xét bảo vệ: giữ 292 s (đã chấp nhận) hay mở lại tối ưu khi cần (mục 4.4).
4. Xem các commit `881975a` … commit tài liệu cuối phiên trước khi push. Không push trong phiên này.
5. Chạy thử trên trình duyệt: `/quyen` (bản cuối: SV nộp, GVHD xác nhận), `/thu-vien`, `/quan-ly-pdt/quyet-dinh`, `/quan-ly-pdt/liem-chinh`, và kịch bản trong `docs/DEMO.md`.
6. Kiểm IIS (mục 4.8) nếu trường dùng Windows Server.
