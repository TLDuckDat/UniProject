# Báo cáo sáng – phiên 2, chạy tự động không giám sát

Ngày 18/11/2026. Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` (mục «KẾ HOẠCH CHẠY TỰ ĐỘNG – PHIÊN 2», «Vấn đề mở», «Quyết định tạm», «Nợ kỹ thuật»).

## 1. Trạng thái theo kế hoạch phiên 2

| Mục | Trạng thái | Commit | Ghi chú |
|---|---|---|---|
| P2.1a Đẩy xét theo lượt | **Xong** | `ef084ce` | Lưu thời điểm, người đẩy, danh sách SV; SV đã đẩy được đánh dấu; đẩy lại cần xác nhận; không đổi trạng thái |
| P2.1b Khung đơn nhiều bước | **Xong** | `32bf6b3` | `CauHinhLuongDon` có số bước, vai trò và phạm vi từng bước; đơn chuyển bước kế tiếp |
| P2.1c Quyết định Nháp → Ban hành | **Backend xong** | `0a12c4e` | Nháp sửa tự do; ban hành cần số và scan, khóa dữ liệu; sau đó chỉ đổi bằng điều chỉnh. **Giao diện tạo nháp, gắn scan, ban hành, điều chỉnh chưa có** |
| P2.2 Spec trang chấm điểm (12.8) | **Xong** | `c885183` | Cờ E09 trong payload, chặn lưu khi chưa có điểm, nút xuất Excel đúng đợt |
| P2.3 Đơn cũ sang khung chung | **Một phần** | `069da63` | C03, C04 (xin dừng), C05 (gia hạn) đi qua khung chung với hiệu lực theo loại. Chưa chuyển: đổi GVHD/đề tài, hoãn bảo vệ, vắng, khiếu nại, phúc khảo (cần BA, xem mục 5) |
| P2.4 Gắn đối tượng, điều chỉnh | **Backend xong** | `71440c8` | Gắn/bỏ đối tượng khi còn nháp; liệt kê quyết định điều chỉnh. Giao diện chưa có |
| P2.5 Thư viện, hồ sơ của tôi, báo cáo Excel (13.8, 14.3) | **Xong** | `589dfc2` | Hàng đợi tiếp nhận bản cuối; SV xem dòng thời gian hồ sơ; bốn nút báo cáo Excel trên chi tiết đợt |
| P2.6a Giới hạn tải tệp (15.4) | **Xong** | `88673d4` | Một tham số `Files:GioiHanToiDaMB` cho nginx, IIS, Kestrel, FormOptions. Quyển 100 MB, tệp khác 20 MB (quyết định tạm). 413 JSON tiếng Việt. **IIS chưa kiểm trên máy thật** |
| P2.6b Kiểm Linux (15.4) | **Một phần** | (trong `a3fb601` và mục PROGRESS) | Web: 34 file, 139 test xanh trong container Linux. Domain: 437 test xanh trong container SDK Linux. **Bộ tích hợp chưa chạy được trong container Linux** |
| P2.7 E2E trình duyệt (15.1) | **Một phần** | `a3fb601` | Playwright 1.65.1, 4/4 test đạt trên dữ liệu dev (PĐT, SV, thư viện, phân quyền 403). **Chưa có trọn luồng một đợt và luồng làm lại** |
| P2.8 Hiệu năng (15.3) | **Đo xong; xét giao KHÔNG ĐẠT** | `c828e97` | Harness ngoài solution (`tests/Upm.Perf.Tests`). Chi tiết mục 3 |
| P2.9 Hướng dẫn theo vai trò (15.5) | **Một phần** | (commit cuối phiên) | `HUONG-DAN-SU-DUNG.md` đã cập nhật cho các màn hình mới; còn các màn hình chưa có giao diện ghi rõ «(chưa có)» |
| P2.10 Báo cáo này | **Xong** | (commit cuối phiên) | |

Các commit phiên 2 theo thứ tự: `91bc13e` kế hoạch → `ef084ce` P2.1a → `32bf6b3` P2.1b → `0a12c4e` P2.1c → `c885183` P2.2 → `069da63` P2.3 → `71440c8` P2.4 → `589dfc2` P2.5 → `88673d4` P2.6a → `c828e97` P2.8 → `a3fb601` P2.7.

## 2. Test hiện tại (lần gate gần nhất)

- `dotnet build Upm.sln`: exit 0, 0 lỗi.
- `dotnet test Upm.sln`: **Domain 437/437**, **Integration 265/265**, exit 0 (sau sửa thêm hàng loạt, `c828e97`).
- Web: `npm run lint` exit 0; `npm run build` exit 0; `npm test` **34 file / 139 test** đạt; `npm run e2e` **4/4** đạt.
- `scripts\check-licenses.cmd`: exit 0 (sau khi thêm `@playwright/test`, dev, Apache-2.0).
- Linux (container, bản xuất từ git): web 34/34 file, 139/139 test; Domain 437/437.
- Tích hợp chưa chạy trên Linux (cần Docker socket và cấu hình Testcontainers).

## 3. Số đo hiệu năng (15.3), 5.000 SV

Máy: Windows 10, 16 CPU, 31 GB RAM, SQL Server 2022 trong Docker Desktop, .NET 10 Release.

| Bước | Thời gian | Kết quả |
|---|---|---|
| Nhập SV 5.000 dòng (xem trước / ghi) | 22 s / 36 s | hợp lệ 5.000 |
| Nhập điểm 65.000 dòng (xem trước / ghi) | 268 s / 459 s | hợp lệ 65.000 (chậm, xem mục 4) |
| Nhập tiến độ 5.000 dòng | 10 s / 24 s | hợp lệ 5.000 |
| Thêm hồ sơ theo lọc khóa 65 | 7 s | 5.012 hồ sơ (trước khi sửa: chỉ 1.000) |
| **Job xét giao 5.012 hồ sơ** | **339 s** | **KHÔNG ĐẠT** (mục tiêu < 120 s) |
| Job xét bảo vệ | chưa đo | job chỉ xét hồ sơ đã nộp quyển; dữ liệu đo chưa có |
| Danh sách hồ sơ trong đợt (50 dòng) | 66 ms | ĐẠT |
| Tìm hồ sơ (q) | 48 ms | ĐẠT |
| Danh sách khiếu nại | 13 ms | ĐẠT |
| Hộp đơn chờ xử lý | 11 ms | ĐẠT |

Xét giao: khoảng 13,6 lệnh SQL và 78–93 ms mỗi hồ sơ. Đạt mục tiêu cần ≤ 24 ms mỗi hồ sơ, nên phải đổi thiết kế (xem mục 4).

## 4. Vấn đề mở (cần bạn xem)

1. **[15.3] Xét giao 339 s cho 5.000 hồ sơ, mục tiêu 120 s.** Không sửa được bằng tinh chỉnh nhỏ. Hai hướng cần quyết định: (a) nạp dữ liệu theo lô, bỏ đọc lại snapshot khi chạy job, một giao dịch mỗi lô có savepoint; (b) nhiều worker song song, mỗi worker một `DbContext` từ `IDbContextFactory`. (b) đổi thiết kế, cần xác nhận.
2. **[15.3] Nhập điểm 65.000 dòng mất ~12 phút**: tra cứu SV và học phần từng dòng. Nên gom theo lô.
3. **[15.3] Xét bảo vệ chưa đo được** vì thiếu dữ liệu quyển, ý kiến GVHD, đọc duyệt ở trạng thái đúng.
4. **[15.4] IIS chưa kiểm trên máy thật.** Script `deploy/iis/sinh-web-config.ps1` đã kiểm trên web.config mẫu. Cần kiểm 413 khi vượt Content-Length, 404.13 trả `tep-qua-lon.json`, và `IISServerOptions`.
5. **[15.4] Bộ tích hợp chưa chạy trong container Linux.**
6. **[15.1] E2E chưa có trọn luồng một đợt và luồng làm lại.**
7. **[15.1] npm audit: 40 cảnh báo (22 trung bình, 18 cao) có sẵn trước khi thêm Playwright.** Chủ yếu ECharts (XSS) và minimatch. Không nâng gói lớn theo quy tắc; cần đánh giá từng gói.
8. **Quyết định (13.5, P2.1c, P2.4)**: backend đủ, giao diện tạo nháp, gắn scan, ban hành, điều chỉnh chưa có. Cần danh sách cơ sở cho giao diện.
9. **Nợ nhỏ**: giá trị mặc định giới hạn tải tệp ở bốn chỗ (`TepOptions`, `appsettings.json`, script nginx, compose) phải đổi tay đồng bộ; Kestrel áp 110 MB cho mọi yêu cầu.

## 5. Quyết định tạm – cần BA hoặc Khoa xác nhận

- **[15.4] Giới hạn tải tệp (Khoa)**: quyển ĐATN 100 MB, tệp khác 20 MB. **BanSuaSauBV** xếp vào nhóm quyển (đề bài liệt kê NopQuyen, BanSuaGap, BanCuoi).
- **[13.2] Nút «Đẩy xét»**: ghi lượt đẩy và đánh dấu SV, **không đổi trạng thái** hồ sơ.
- **[13.4] Khung đơn**: TamDung → Phòng ĐT, 7 ngày. Các đơn cũ (đổi GVHD, đề tài, hoãn bảo vệ…) chưa chuyển sang khung chung, chờ BA.
- **[13.5] Quyết định tạo ở giao diện đã gắn số** (`DaKhoaDuLieu = true`); bản scan gắn một lần khi còn nháp.
- **[14.2] Dashboard** và **[13.2] G05** (UTC-2026 chờ quy chế mới).

## 6. Nợ chưa làm (chi tiết trong PROGRESS «Nợ kỹ thuật»)

- 13.4: chuyển đơn cũ; đính kèm và nhắc hạn đơn; job tự quay lại khi hết hạn tạm dừng.
- 13.5: giao diện tạo, ban hành, điều chỉnh quyết định.
- 13.6: nhiều tệp đính kèm; nhắc hạn liêm chính.
- 14.2: dashboard Lãnh đạo Khoa, Trưởng BM.
- 15.1: trọn luồng một đợt; luồng làm lại.
- 15.4: kiểm stack compose đầy đủ, sao lưu và khôi phục, HTTPS.

## 7. Danh sách việc trước khi demo/triển khai

Những gì còn thiếu để chạy thật ở trường:

**Quyết định (cần người phụ trách)**
- [ ] Khoa xác nhận 100 MB (quyển) và 20 MB (tệp khác); xác nhận BanSuaSauBV thuộc nhóm quyển.
- [ ] BA xác nhận nút «Đẩy xét» không đổi trạng thái; khung đơn một bước cho đơn chưa chuyển; các mục quyết định tạm ở mục 5.
- [ ] Chọn hướng tối ưu xét giao (lô tuần tự hoặc worker song song) trước khi chạy cho khóa lớn (5.000 SV mất ~6 phút).

**Hạ tầng và triển khai**
- [ ] Kiểm IIS trên máy Windows Server thật, hoặc chốt triển khai bằng Docker Linux (`docker-compose.prod.yml`).
- [ ] Đặt `.env.prod`: mật khẩu SQL, `Jwt__SigningKey` ≥ 32 byte, `ConnectionStrings__Upm`, `PUBLIC_ORIGIN` (https), `Files__GioiHanToiDaMB`.
- [ ] Bật HTTPS và cookie `Secure` (`Jwt:RefreshCookieSecure`); kiểm `SameSite` với tên miền thật.
- [ ] Tắt tài khoản dev và mật khẩu seed; xóa dữ liệu mẫu trước khi nhập thật (`SeedSampleData=false`).
- [ ] Thay Mailpit bằng SMTP của trường; kiểm gửi thư thật.
- [ ] Sao lưu hằng đêm và thử khôi phục trên máy khác (`docs/TRIEN-KHAI.md` mục 4).
- [ ] Chạy migration có kiểm soát bằng script idempotent; không tự migrate ở production.
- [ ] Hangfire và bộ đếm đăng nhập chạy trong bộ nhớ của một instance; nếu nhiều instance cần chuyển sang phân tán.

**Dữ liệu**
- [ ] Nhập SV, điểm, tiến độ thật qua CSV; kiểm từng lỗi dòng trước khi xác nhận. Điểm 65.000 dòng mất ~12 phút.
- [ ] Kiểm cấu hình RuleSet cho các khóa (K64–K65 UTC-2021; K67+ UTC-2026 chờ quy chế).

**Kiểm thử trước demo**
- [ ] Chạy `npm run e2e` và `dotnet test` trên máy demo; chạy `dotnet test tests/Upm.Perf.Tests -c Release` để có số đo trên phần cứng đó.
- [ ] Thử tay luồng một đợt đầy đủ (mở đợt → xét giao → đề tài → phân công → quyết định → quyển → đọc duyệt → bảo vệ → chốt → bản cuối) với dữ liệu thật.
- [ ] Thử tải tệp sát giới hạn (100 MB và 20 MB) qua nginx và qua IIS.

**Tài liệu**
- [ ] Rà `docs/HUONG-DAN-SU-DUNG.md` với người dùng từng vai trò; bổ sung màn hình khi làm xong giao diện còn thiếu.

## 8. Việc cần làm khi thức dậy

1. Xác nhận các quyết định tạm ở mục 5, đặc biệt **100/20 MB** và **nút «Đẩy xét»**.
2. Chọn hướng tối ưu xét giao (mục 4.1). Đây là quyết định thiết kế, chưa làm.
3. Xem các commit `91bc13e`…`a3fb601` và commit cuối phiên trước khi push (không push trong phiên này).
4. Chạy thử trên trình duyệt: trang xét tốt nghiệp, hộp đơn C03, hồ sơ của tôi, hàng đợi thư viện, báo cáo Excel.
5. Kiểm IIS (mục 4.4) nếu trường dùng Windows Server.
6. Quyết định có làm giao diện quyết định (tạo, ban hành, điều chỉnh) ngay không; đây là phần còn thiếu lớn nhất ở phía PĐT.
