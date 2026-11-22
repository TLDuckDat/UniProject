# Triển khai UPM

Tài liệu này mô tả cách đóng gói và triển khai (Phần 15.4). Trạng thái các bước đã kiểm chứng được ghi ở cuối.

## 1. Thành phần

| Thành phần | Nguồn | Ghi chú |
|---|---|---|
| API | `Dockerfile.api` (ASP.NET Core 10) | cổng 8080, `ASPNETCORE_ENVIRONMENT=Production` |
| Web | `web/Dockerfile` (Angular build production → nginx) | cổng 80; nginx proxy `/api` và `/health` sang API; fallback `index.html` |
| CSDL | SQL Server 2022 | `docker-compose.prod.yml` (mẫu); production nên dùng SQL Server có sẵn của trường |

Phải phục vụ web và API **cùng một origin** (qua nginx): cookie làm mới phiên có `SameSite=Strict`, `Path=/api/v1/auth`.

## 2. Biến môi trường (không commit)

Tạo `.env.prod` cạnh `docker-compose.prod.yml`:

```
MSSQL_SA_PASSWORD=<mật khẩu mạnh>
ConnectionStrings__Upm=Server=sqlserver,1433;Database=Upm;User Id=sa;Password=<mật khẩu>;TrustServerCertificate=True
Jwt__SigningKey=<chuỗi ngẫu nhiên ≥ 32 byte>
PUBLIC_ORIGIN=https://<tên-miền-trường>
WEB_PORT=80
Files__GioiHanToiDaMB=100
Smtp__Host=<máy chủ SMTP của trường>
Smtp__Port=25
Smtp__From=upm@utc.edu.vn
```

`Smtp__Host` không có mặc định ở production (appsettings.json để trống): thiếu thì email nhắc việc vào hàng đợi `EmailCho` với lỗi «Chưa cấu hình Smtp:Host», không gửi nhầm sang Mailpit (`localhost:1025` chỉ có ở appsettings.Development.json). `Quyen:DaoVanTuDong` = `false` ở production (bộ kiểm đạo văn tự động hiện là bản giả lập); dev bật `true`.

`Files__GioiHanToiDaMB` là trần dung lượng mọi tệp tải lên (MB, mặc định 100); xem mục 8.

`Jwt__SigningKey` bắt buộc ≥ 32 byte (kiểm khi khởi động). Không dùng khóa mẫu của môi trường dev.

## 3. Migration (không tự chạy ở Production)

`Database:MigrateOnStartup` mặc định `false` và **phải giữ như vậy ở Production**. Chạy migration có kiểm soát bằng script:

```
dotnet ef migrations script --idempotent -p src/Upm.Infrastructure -s src/Upm.Api -o migrate.sql
```

Xem `migrate.sql`, sao lưu CSDL, rồi áp dụng bằng `sqlcmd` hoặc SSMS. Không chạy `database update` trực tiếp trên CSDL thật.

## 4. Sao lưu CSDL

- Sao lưu đầy đủ hằng đêm: `BACKUP DATABASE [Upm] TO DISK = N'/var/opt/mssql/backup/Upm-full.bak' WITH COMPRESSION, INIT;`
- Sao lưu nhật ký giao dịch mỗi 15 phút (chế độ phục hồi FULL).
- Thử khôi phục định kỳ trên máy khác. Tệp đính kèm (`IFileStorage`, mặc định ổ đĩa) cần sao lưu cùng thư mục lưu trữ.

## 5. Triển khai

Linux + Docker:

```
docker compose -f docker-compose.prod.yml --env-file .env.prod up -d --build
curl -fsS http://localhost/health
```

Windows Server (IIS hoặc Docker Desktop): dùng cùng Dockerfile; hoặc publish API (`dotnet publish src/Upm.Api -c Release -o <thư mục>`) đặt sau IIS (ASP.NET Core Module), chạy `deploy/iis/sinh-web-config.ps1 -ThuMucPublish <thư mục>` để sinh giới hạn tải tệp (mục 8), và phục vụ `web/dist/web/browser` bằng IIS với URL Rewrite cho fallback SPA và reverse proxy `/api` sang API.

## 6. Kiểm chứng đã thực hiện

- `docker build -f Dockerfile.api` (ghi tại `upm-api:verify`): thành công.
- Chạy image API ở `ASPNETCORE_ENVIRONMENT=Production` với CSDL dev: `/api/v1/ping` 200, `/health` 200.
- `docker build -f web/Dockerfile` (ghi tại `upm-web:verify`): thành công (npm ci + build production + nginx).
- Chạy image web cùng mạng với một container giả tên `api`: trang gốc 200, mọi đường dẫn SPA trả `index.html` (200), `/api/...` được proxy (502 vì giả lập không phục vụ API).
- Giới hạn tải tệp (Phần 15.4):
  - `docker build -f web/Dockerfile -t upm-web-test .` thành công. Trong image, `nginx -T` cho `client_max_body_size 110m` và trang 413 JSON.
  - Container web nhận yêu cầu `Content-Length` 200 MB: trả 413 `application/problem+json`, mã `UPM_TEP_VUOT_TRAN_GIOI_HAN`, không có trang HTML.
  - Script nginx chạy bằng `sh` trên bản sao: mặc định 110m; trần 10 MB → 11m; giá trị `abc` hoặc `0` → thoát lỗi 1.
  - Script IIS chạy trên thư mục publish giả (web.config kiểu `dotnet publish`): `maxAllowedContentLength = 115343360` (khớp `TranByte(100)` của API); chạy lại hai lần không nhân đôi `security`/`httpErrors`.
  - Test tích hợp `P26_*` (9 test): dẫn xuất từ một tham số, giới hạn theo loại trả đúng mã, 413 khi vượt truyền tải, đường không có Content-Length, `GET api/v1/tep/gioi-han`.
  - Chưa kiểm trên IIS thật (cần máy Windows Server có IIS và module ASP.NET Core); xem "Vấn đề mở" trong `docs/PROGRESS.md`.
- Chưa kiểm chứng: chạy đầy đủ stack `docker-compose.prod.yml` trên máy sạch, khôi phục sao lưu, triển khai IIS, HTTPS.

## 7. Lưu ý vận hành

- Hangfire cần CSDL khi khởi động: API không chạy được nếu chuỗi kết nối sai (đây là hành vi có sẵn, không phải lỗi đóng gói).
- Nginx phân giải tên `api` lúc khởi động: chỉ chạy được khi service `api` đã có trong cùng mạng (như compose).

## 8. Giới hạn tải tệp (Phần 15.4)

Một tham số duy nhất: **`Files:GioiHanToiDaMB`** (MB, mặc định 100) là trần của mọi tệp tải lên. Từ đó dẫn xuất giới hạn truyền tải = trần × 1,10 (dư 10% cho phần header multipart), đặt cùng một giá trị ở bốn nơi:

| Nơi | Cấu hình | Với trần 100 MB | Nguồn giá trị |
|---|---|---|---|
| nginx (web) | `client_max_body_size` | `110m` (làm tròn lên MB) | `web/nginx/10-gioi-han-tai-len.sh` đọc `Files__GioiHanToiDaMB` lúc khởi động container |
| IIS (`web.config`) | `requestLimits maxAllowedContentLength` | 115 343 360 byte | `deploy/iis/sinh-web-config.ps1` đọc `Files:GioiHanToiDaMB` (biến môi trường trước, rồi `appsettings.json` cạnh web.config) |
| Kestrel (API) | `Limits.MaxRequestBodySize` | 115 343 360 byte | `Program.cs` đọc `Files:GioiHanToiDaMB` lúc khởi động |
| FormOptions (API) | `MultipartBodyLengthLimit` | 115 343 360 byte | cùng tham số; `IISServerOptions.MaxRequestBodySize` nhận cùng giá trị khi API chạy in-process trên IIS |

Giới hạn theo loại kiểm trong ứng dụng, không được vượt trần (API không khởi động nếu sai, xem `TepOptionsValidator`):

| Loại tệp | Tham số | Mặc định | Mã lỗi khi vượt |
|---|---|---|---|
| Quyển ĐATN (NopQuyen, BanSuaGap, BanSuaSauBV, BanCuoi) | `Files:GioiHanQuyenMB` | 100 MB | `UPM_QUYEN_QUA_GIOI_HAN` (422) |
| Tệp khác (scan QĐ, minh chứng, báo cáo tiến độ, đính kèm quyển, file import) | `Files:GioiHanTaiLieuKhacMB` | 20 MB | `UPM_TEP_QUA_GIOI_HAN` (422) |
| Vượt giới hạn truyền tải | (theo trần) | 110 MB | `UPM_TEP_VUOT_TRAN_GIOI_HAN` (413) |

> **Quyết định tạm – cần Khoa xác nhận:** 100 MB cho quyển ĐATN và 20 MB cho tệp khác. Mục "Quyết định tạm" trong `docs/PROGRESS.md` ghi chi tiết.

Mọi lỗi trên là ProblemDetails tiếng Việt có `code`. nginx trả 413 bằng JSON (`application/problem+json`); IIS trả 413 và 404.13 bằng tệp `tep-qua-lon.json` đặt cạnh web.config. Giao diện gọi `GET api/v1/tep/gioi-han` và kiểm kích thước ngay khi chọn tệp, trước khi tải lên.

### Cách đặt tham số

- **Docker/Linux:** thêm `Files__GioiHanToiDaMB=<MB>` vào `.env.prod`. Compose truyền biến này cho cả `api` và `web`; không đặt thì cả hai dùng 100. Đổi xong chạy lại `docker compose -f docker-compose.prod.yml --env-file .env.prod up -d --build`.
- **IIS:** đổi `Files:GioiHanToiDaMB` trong `appsettings.json` của thư mục publish (hoặc đặt biến môi trường `Files__GioiHanToiDaMB`), rồi chạy lại:

  ```
  dotnet publish src/Upm.Api -c Release -o C:\inetpub\upm-api
  powershell -ExecutionPolicy Bypass -File deploy\iis\sinh-web-config.ps1 -ThuMucPublish C:\inetpub\upm-api
  ```

  Script được lưu UTF-8 có BOM (Windows PowerShell 5.1 cần BOM để đọc tiếng Việt). Chạy lại nhiều lần đều an toàn.

- **Phải khớp nhau:** nginx, IIS và API dùng cùng một trần. Nếu đổi một nơi mà quên nơi khác, tệp nằm giữa hai giới hạn sẽ bị chặn ở proxy với lỗi không có mã nghiệp vụ.

### Lưu ý

- Trang 413 của nginx ghi sẵn số MB lúc khởi động, nên đổi tham số phải khởi động lại container nginx (lệnh `up --build` ở trên đã làm việc này).
- Yêu cầu không có `Content-Length` (gửi chunked) không bị middleware chặn sớm. Lỗi vẫn đi qua kiểm dữ liệu của API và trả 413 cùng mã; nginx và Kestrel vẫn chặn theo giới hạn truyền tải.

## 9. Kiểm thử trình duyệt E2E (Phần 15.1)

Bộ `web/e2e/*.e2e.ts` chạy bằng Playwright và **tự quản CSDL**: mỗi lần `npm run e2e` tạo CSDL tên duy nhất `UpmE2E_<yyyyMMddHHmmss>_<pid>` trên SQL Server dev, khởi động API (Development, migration + `Seed:Demo`) trên CSDL đó cùng web dev server, rồi **xóa CSDL khi Playwright kết thúc – kể cả khi test lỗi hoặc Ctrl+C**. Lần chạy sau dọn CSDL E2E bỏ sót (tiến trình bị giết cứng) cũ hơn 6 giờ. Chỉ xóa tên đúng mẫu `UpmE2E_…`; không đụng CSDL khác. Điều kiện: Docker với container `upm-sqlserver` (đổi bằng `UPM_E2E_SQL_CONTAINER`, `UPM_E2E_SQL_SERVER`, `UPM_E2E_SQL_PASSWORD`), cổng 5080 trống (API của lần chạy, không dùng lại API đang chạy). Giữ CSDL để điều tra: `UPM_E2E_GIU_CSDL=1`.

```
cd web
npx playwright install chromium     # lần đầu; hoặc đặt PW_CHROMIUM_PATH tới một Chromium có sẵn
npm run e2e
```

Tài khoản dùng mật khẩu dev (`UPM_E2E_MAT_KHAU`, mặc định là mật khẩu seed). Bộ hiện có 18 test (luồng demo, làm lại, quyết định, Giáo vụ xếp lịch, Lãnh đạo Khoa đề xuất Hội đồng); kết quả lần chạy gần nhất trong `docs/BAO-CAO-SANG.md`. Trọn luồng một đợt từ đầu bằng giao diện chưa có bộ kiểm; xem `docs/PROGRESS.md`.

## 10. Đo hiệu năng (Phần 15.3)

Harness `tests/Upm.Perf.Tests` (không nằm trong `Upm.sln`, vì chạy khoảng 25 phút và cần Docker):

```
dotnet test tests/Upm.Perf.Tests -c Release
```

Tùy chọn: `UPM_PERF_SO_SV=<số>` (mặc định 5000), `UPM_PERF_KET_QUA=<đường dẫn .md>` (mặc định cạnh tệp chạy). Harness seed SV, điểm và tiến độ qua đường nhập CSV thật, tạo đợt, thêm hồ sơ theo lọc, chạy job xét giao và xét bảo vệ qua Hangfire, rồi đo trang danh sách (5 lần, lấy trung vị).

Số đo lần cuối (P3.1–P3.2, Windows 10, 16 CPU, 31 GB RAM, SQL Server 2022 trong Docker Desktop, cấu hình Release, 2026-11-18). Số cũ trước khi xét theo lô giữ trong PROGRESS:

| Bước | Thời gian | Ghi chú |
|---|---|---|
| Khởi động API + migrate + seed mẫu | 31,3 s | |
| Nhập SV 5.000 dòng: xem trước / ghi | 26,5 s / 43,1 s | hợp lệ 5.000 |
| Nhập điểm 65.000 dòng: xem trước / ghi | 297,4 s / 489,7 s | hợp lệ 65.000 (~13 phút, xem PROGRESS) |
| Nhập tiến độ 5.000 dòng: xem trước / ghi | 11,6 s / 26,9 s | |
| Thêm hồ sơ theo lọc khóa 65 | 7,8 s | 5.012 hồ sơ |
| **Job xét giao, 5.012 hồ sơ (xét theo lô 500)** | **35,3 s** | **ĐẠT** (mục tiêu < 120 s) |
| **Job xét bảo vệ, 5.008 hồ sơ (xét theo lô 500)** | **292,3 s** | **CHƯA ĐẠT** (mục tiêu < 120 s). Điểm nghẽn: truy vấn đọc bằng chứng của workflow mỗi lần chuyển trạng thái (~12 truy vấn/hồ sơ), xem PROGRESS «Vấn đề mở» |
| Danh sách hồ sơ trong đợt (50 dòng) | 53 ms (trung vị) | ĐẠT (< 1 s) |
| Tìm hồ sơ (q=65PF0) | 60 ms | ĐẠT |
| Danh sách khiếu nại theo đợt | 11 ms | ĐẠT |
| Hộp đơn chờ xử lý | 16 ms | ĐẠT |

Hạn chế: số đo phụ thuộc độ trễ của Docker Desktop (mỗi lệnh SQL khoảng 2,5–3,5 ms). Trên SQL Server thật độ trễ thấp hơn, nhưng xét bảo vệ vẫn chưa đạt 120 s khi chưa giảm số truy vấn đọc bằng chứng của workflow (xem PROGRESS, «Vấn đề mở»). Trang danh sách đạt với mọi kích thước đo.
