# Triển khai UPM

Tài liệu này mô tả cách đóng gói và triển khai (Phần 15.4). Trạng thái các bước đã kiểm chứng được ghi ở cuối.

## 1. Thành phần

| Thành phần | Nguồn | Ghi chú |
|---|---|---|
| API | `Dockerfile.api` (ASP.NET Core 10) | cổng 8080, `ASPNETCORE_ENVIRONMENT=Production` |
| Web | `web/Dockerfile` (Angular build production → nginx) | cổng 80; nginx proxy `/api` và `/health` sang API; fallback `index.html` |
| CSDL | SQL Server 2022 | `docker-compose.prod.yml` (mẫu); production nên dùng SQL Server có sẵn của trường |

Phải phục vụ web và API **cùng một origin** (qua nginx): cookie làm mới phiên có `SameSite=Strict`, `Path=/api/v1/auth`.

## 2. Cấu hình bắt buộc khi triển khai

Nguyên tắc: giá trị KHÔNG bí mật nằm trong `src/Upm.Api/appsettings.json` (có thể để trống có chủ đích); bí mật và giá trị riêng của trường đặt bằng **biến môi trường** (`.env.prod` cạnh `docker-compose.prod.yml`, không commit). Tên biến dùng `__` thay `:` (ví dụ `Smtp__Host` ↔ `Smtp:Host`). Không có giá trị mặc định ngầm trong code cho production (dev dùng `appsettings.Development.json`). `tests/Upm.Api.ConfigTests` khởi động API bằng appsettings.json thật để bắt thiếu cấu hình.

### 2.1 Biến môi trường

| Biến | Bắt buộc | Giá trị mẫu | Nếu thiếu / sai, hệ thống báo gì |
|---|---|---|---|
| `ConnectionStrings__Upm` | **Có** | `Server=sqlserver,1433;Database=Upm;User Id=upm_app;Password=<mật khẩu>;TrustServerCertificate=True` | API dừng ngay khi khởi động: `InvalidOperationException: The ConnectionString property has not been initialized.` (appsettings.json để trống). Sai máy chủ: Hangfire ghi `SqlException … server was not found` và thử lại; API không phục vụ được. Compose báo «Đặt chuỗi kết nối trong .env.prod» nếu biến trống. |
| `Jwt__SigningKey` | **Có** (bí mật) | chuỗi ngẫu nhiên ≥ 32 byte, ví dụ `openssl rand -base64 48` | API dừng ngay khi khởi động: `OptionsValidationException: Jwt:SigningKey phải dài tối thiểu 32 byte.` Compose báo «Đặt khóa ký JWT (>= 32 byte)». Không dùng khóa mẫu của dev. |
| `MSSQL_SA_PASSWORD` | Có nếu dùng SQL Server trong compose | mật khẩu mạnh (≥ 8 ký tự, đủ loại) | Compose dừng: «Đặt MSSQL_SA_PASSWORD trong .env.prod». Production nên dùng SQL Server có sẵn của trường và tài khoản riêng, không `sa`. |
| `Files__Root` | **Có** (compose mẫu đặt sẵn `/data/tep` + volume `upm-tep-prod`) | `/data/tep` (Linux) · `D:\UPM\tep` (Windows/IIS) | Thiếu: mặc định `App_Data/tep` cạnh `Upm.Api.dll` – trong image Docker thư mục `/app` thuộc root nên **tải tệp lỗi** (không ghi được), và nếu ghi được thì **mất khi build lại container**. Thư mục phải nằm trên volume/ổ đĩa được sao lưu (mục 4). |
| `Smtp__Host` | **Có** (production) | `smtp.utc.edu.vn` | API **dừng ngay khi khởi động**: `OptionsValidationException: Chưa cấu hình Smtp:Host (biến môi trường Smtp__Host): production cần máy chủ SMTP của trường.` Compose báo «Đặt Smtp__Host …». Không có mặc định Mailpit (`localhost:1025` chỉ ở appsettings.Development.json). |
| `Smtp__Port` | Không (mặc định **587**) | `587` (StartTls) · `465` (SslOnConnect) | Ngoài 1–65535: API dừng khi khởi động («Smtp:Port phải trong khoảng 1–65535»). Đúng khoảng nhưng sai cổng: lỗi kết nối ghi vào `EmailCho.LoiCuoi`, job gửi lại theo lịch. |
| `Smtp__BaoMat` | Không (mặc định **`StartTls`**) | `StartTls` · `SslOnConnect` · `None` | Giá trị khác ba giá trị trên: API dừng khi khởi động. `None` chỉ dùng khi máy chủ nội bộ không hỗ trợ TLS và **không đăng nhập**: có `Smtp__User` mà `None` → API dừng («Không gửi mật khẩu SMTP qua kết nối không mã hóa…»). Máy chủ không hỗ trợ chế độ đã chọn hoặc chứng chỉ không hợp lệ: lỗi ghi vào `EmailCho.LoiCuoi`. |
| `Smtp__User`, `Smtp__Password` | Nếu máy chủ yêu cầu đăng nhập (bí mật) | tài khoản SMTP của trường | **Chỉ đặt bằng biến môi trường**: nếu có trong tệp `appsettings*.json` → API dừng khi khởi động («Smtp:Password chỉ được đặt bằng biến môi trường Smtp__Password…», ở mọi môi trường). Chỉ đặt một trong hai → API dừng («Smtp__User và Smtp__Password phải đặt cùng nhau…»). Sai mật khẩu: lỗi xác thực ghi vào `EmailCho.LoiCuoi`. |
| `Smtp__From` | Không (mặc định `upm@utc.edu.vn`) | `upm@utc.edu.vn` | Không phải địa chỉ email hợp lệ: API dừng khi khởi động («Smtp:From không phải địa chỉ email hợp lệ…»). |
| `PUBLIC_ORIGIN` → `Cors__AllowedOrigins__0` | Có | `https://datn.utc.edu.vn` | Mặc định compose `http://localhost`. Web và API phục vụ cùng origin qua nginx nên CORS ít khi dùng; origin sai chỉ ảnh hưởng gọi API từ origin khác (trình duyệt chặn CORS). |
| `WEB_PORT` | Không (mặc định 80) | `80` | — |
| `Files__GioiHanToiDaMB` | Không (mặc định 100) | `100` | Ngoài khoảng 1–1024: API dừng khi khởi động với `Files:GioiHanToiDaMB phải trong khoảng 1–1024 MB …` (mục 8). Cùng biến cho nginx (`web`). |
| `Files__GioiHanQuyenMB`, `Files__GioiHanTaiLieuKhacMB` | Không (100 / 20) | `100`, `20` | Lớn hơn trần hoặc < 1: API dừng khi khởi động với thông báo nêu đúng khóa. |
| `ForwardedHeaders__KnownProxies__0` / `ForwardedHeaders__KnownNetworks__0` | Nên đặt | IP/CIDR của nginx, ví dụ `172.18.0.0/16` | Không lỗi; nhưng API thấy IP của nginx thay IP người dùng → giới hạn đăng nhập theo IP (`XacThuc:SoLanDangNhapMoiPhut`, 300/phút) tính chung cho mọi người và log mất IP thật. |
| `Clock__TimeZone` | Không (mặc định `Asia/Ho_Chi_Minh`) | `Asia/Ho_Chi_Minh` | Múi giờ không tồn tại: API dừng khi đăng ký job định kỳ (`TimeZoneNotFoundException`). |

### 2.2 Giá trị phải GIỮ như appsettings.json ở production

| Khóa | Giá trị production | Lý do |
|---|---|---|
| `Database:MigrateOnStartup` | `false` | Migration chạy bằng script có kiểm soát (mục 3). Hangfire mở CSDL ngay khi API khởi động nên **migrate trước rồi mới khởi động API**. |
| `Database:SeedSampleData`, `Seed:Demo` | `false` | Dữ liệu mẫu và bộ demo chỉ cho Development (tài khoản và mật khẩu dev). |
| `Quyen:DaoVanTuDong` | `false` | Bộ kiểm đạo văn tự động hiện là bản giả lập; đạo văn nhập tay theo `ThamSoDaoVan`. |
| `Jwt:RefreshCookieSecure` | `true` | Cookie làm mới phiên chỉ gửi qua HTTPS – phải bật HTTPS (mục 7). |
| `QuanTri:ChoPhepChuyenVaiTro` | `false` | Quản trị đóng vai tài khoản khác chỉ để kiểm thử (Development/môi trường thử); có audit nhưng không dùng trên dữ liệu thật. |
| `Swagger:Enabled`, `Hangfire:DashboardEnabled` | `false` | Bật tạm khi cần chẩn đoán; dashboard Hangfire chỉ cho Quản trị. |

### 2.3 Dữ liệu bắt buộc trước khi dùng (không phải biến môi trường)

| Dữ liệu | Ai nhập | Nếu thiếu |
|---|---|---|
| Lịch học kỳ (`LichHocKy`) của từng cơ sở – ít nhất học kỳ liền kề của đợt sắp mở | Phòng ĐT, trang «Lịch học kỳ» (`/lich-hoc-ky`) | Mở đợt bị chặn: `UPM_DOT_THIEU_LICH_HOC_KY` «Chưa có ngày kết thúc học kỳ liền kề … Phòng ĐT nhập ở «Lịch học kỳ» trước khi mở đợt.» Học kỳ hè có là «học kỳ liền kề» không: chờ BA (O10). |
| Tài khoản Quản trị đầu tiên, danh mục cơ sở/khoa/bộ môn, RuleSet theo khóa | Quản trị | Không đăng nhập/không mở đợt được. Xem `docs/HUONG-DAN-SU-DUNG.md`. |

### 2.4 Mẫu `.env.prod`

Tệp mẫu đầy đủ có chú thích: `.env.prod.example` ở gốc repo (copy thành `.env.prod`, không commit).

```
MSSQL_SA_PASSWORD=<mật khẩu mạnh>
ConnectionStrings__Upm=Server=sqlserver,1433;Database=Upm;User Id=sa;Password=<mật khẩu>;TrustServerCertificate=True
Jwt__SigningKey=<chuỗi ngẫu nhiên ≥ 32 byte>
PUBLIC_ORIGIN=https://<tên-miền-trường>
WEB_PORT=80
Files__Root=/data/tep
Files__GioiHanToiDaMB=100
Smtp__Host=<máy chủ SMTP của trường>
Smtp__Port=587
Smtp__BaoMat=StartTls
Smtp__User=<tài khoản SMTP, nếu máy chủ yêu cầu>
Smtp__Password=<mật khẩu SMTP>
Smtp__From=upm@utc.edu.vn
ForwardedHeaders__KnownNetworks__0=<CIDR mạng docker của nginx>
```

## 3. Migration (không tự chạy ở Production)

`Database:MigrateOnStartup` mặc định `false` và **phải giữ như vậy ở Production**. Chạy migration có kiểm soát bằng script:

```
dotnet ef migrations script --idempotent -p src/Upm.Infrastructure -s src/Upm.Api -o migrate.sql
```

Xem `migrate.sql`, sao lưu CSDL, rồi áp dụng bằng `sqlcmd` hoặc SSMS. Không chạy `database update` trực tiếp trên CSDL thật.

## 4. Sao lưu – khôi phục (CSDL + tệp tải lên)

Một bản sao lưu UPM gồm **hai phần phải đi cùng nhau**: CSDL `Upm` và thư mục tệp tải lên (`Files__Root`, volume `upm-tep-prod`). CSDL lưu đường dẫn/băm của tệp (`TepDinhKem`, `PhienBanQuyen`), nên khôi phục CSDL mà thiếu tệp (hoặc ngược lại) sẽ hỏng liên kết.

### 4.1 Script

| Script | Việc làm |
|---|---|
| `scripts/sao-luu.sh` | `BACKUP DATABASE … WITH COPY_ONLY, CHECKSUM, COMPRESSION` (COPY_ONLY: không làm gãy chuỗi sao lưu nhật ký định kỳ), `RESTORE VERIFYONLY`, nén thư mục tệp thành `tep.tar.gz`, ghi `manifest.txt` (thời điểm, CSDL, số tệp, SHA-256). Ra thư mục `<THU_MUC_RA>/<CSDL>_<yyyyMMdd-HHmmss>/`. |
| `scripts/khoi-phuc.sh <thư mục bản sao lưu>` | Kiểm SHA-256 theo manifest → khôi phục CSDL vào `CSDL_DICH` (tự đổi tên tệp vật lý theo tên đích) → giải nén tệp vào `TEP_VOLUME_DICH` hoặc `TEP_DIR_DICH`. **Từ chối** ghi đè CSDL đã có hoặc volume/thư mục đã có tệp nếu không đặt `GHI_DE=1` (thoát 3). |
| `scripts/kiem-khoi-phuc.sh` | Diễn tập: sao lưu CSDL nguồn + tệp → khôi phục sang CSDL tạm `UpmKhoiPhuc_<thời điểm>` + thư mục tạm → so số bản ghi 24 bảng chính và số tệp → **xóa bản tạm** (kể cả khi lỗi). Không đụng dữ liệu nguồn. Thoát 0 + `DIEN_TAP_OK` khi khớp. |

Biến môi trường dùng chung: `SQL_CONTAINER` (mặc định `upm-sqlserver`; compose prod: tên container của service `sqlserver`, xem `docker compose -f docker-compose.prod.yml ps`), `MSSQL_SA_PASSWORD` (bắt buộc), `CSDL` (mặc định `Upm`), `TEP_VOLUME` (production: `<project>_upm-tep-prod`, xem `docker volume ls`) hoặc `TEP_DIR` (thư mục trên máy), `THU_MUC_RA` (mặc định `./backup`), `NEN=0` nếu SQL Server Express (không hỗ trợ COMPRESSION). Chạy được trên Linux và Git Bash (Windows). SQL Server không chạy bằng Docker (máy chủ SQL của trường): dùng cùng lệnh T-SQL trong script qua `sqlcmd`/SSMS và sao chép thư mục tệp bằng công cụ của máy chủ.

Ví dụ production:

```
MSSQL_SA_PASSWORD=… SQL_CONTAINER=upm-sqlserver-1 TEP_VOLUME=upm_upm-tep-prod THU_MUC_RA=/srv/upm-backup scripts/sao-luu.sh
```

### 4.2 Tần suất và nơi lưu (đề xuất)

| Việc | Tần suất | Ghi chú |
|---|---|---|
| `scripts/sao-luu.sh` (CSDL + tệp) | **Hằng đêm** (cron 01:30, ngoài giờ dùng) | Giữ 14 bản hằng ngày + 8 bản hằng tuần (Chủ nhật) + bản cuối mỗi đợt ĐATN (sau khi chốt điểm và sau khi Thư viện tiếp nhận bản cuối) giữ lâu dài. |
| Sao lưu nhật ký giao dịch | Mỗi 15 phút (chế độ phục hồi FULL) | Do DBA/SQL Agent của trường; script dùng COPY_ONLY nên không ảnh hưởng chuỗi nhật ký. |
| `scripts/kiem-khoi-phuc.sh` (diễn tập) | **Hằng tháng** và trước mỗi lần nâng cấp/migration | Lưu kết quả (bảng so sánh) vào sổ vận hành. |

Nơi lưu: **ít nhất hai nơi, có một nơi ngoài máy chủ chạy UPM** (ổ mạng/NAS của trường hoặc lưu trữ đối tượng). Thư mục sao lưu chứa dữ liệu cá nhân của SV (điểm, quyển) – giới hạn quyền đọc, mã hóa khi lưu ngoài máy chủ. Không lưu bản sao lưu trong volume Docker của chính hệ thống.

### 4.3 Khôi phục khi sự cố

1. Dừng API (`docker compose -f docker-compose.prod.yml stop api`) để không ghi thêm.
2. Chọn bản sao lưu (thư mục `Upm_<thời điểm>`), kiểm `manifest.txt`.
3. **Khuyên dùng**: khôi phục sang tên MỚI rồi chuyển chuỗi kết nối, giữ nguyên CSDL cũ để đối chiếu:
   `CSDL_DICH=Upm_KhoiPhuc TEP_VOLUME_DICH=<volume tệp mới, rỗng> scripts/khoi-phuc.sh /srv/upm-backup/Upm_<thời điểm>`
   rồi đặt `ConnectionStrings__Upm` trỏ `Upm_KhoiPhuc`, gắn volume tệp mới cho `api`.
   Ghi đè tại chỗ chỉ khi chắc chắn: thêm `GHI_DE=1` và `CSDL_DICH=Upm`, `TEP_VOLUME_DICH=<project>_upm-tep-prod`.
4. Nếu bản sao lưu cũ hơn phiên bản code: chạy migration (mục 3) trên CSDL đã khôi phục trước khi bật API.
5. Bật API, kiểm `/health`, đăng nhập PĐT và mở một hồ sơ có quyển (tải tệp được).
6. Dữ liệu phát sinh sau thời điểm sao lưu bị mất (trừ khi khôi phục thêm nhật ký giao dịch): thông báo người dùng nhập lại; ghi `AuditLog`/sổ vận hành.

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
- Cấu hình bắt buộc (23/11/2026): API Production thiếu `ConnectionStrings__Upm` → dừng với «The ConnectionString property has not been initialized.»; thiếu `Jwt__SigningKey` → dừng với «Jwt:SigningKey phải dài tối thiểu 32 byte.» (chạy thật `dotnet run`, `ASPNETCORE_ENVIRONMENT=Production`). Image API (`docker build -f Dockerfile.api`): chạy với volume mới gắn `/data/tep`, người dùng `app` (uid 1654) ghi được `/data/tep` và `/app/logs`, KHÔNG ghi được `/app/App_Data` (đường mặc định cũ) – lý do `Files__Root` là bắt buộc.
- Sao lưu – khôi phục (v1.0.1, 23/11/2026): `scripts/kiem-khoi-phuc.sh` trên CSDL dev `Upm` + thư mục tệp dev (1690 tệp): khôi phục sang `UpmKhoiPhuc_<thời điểm>`, 24 bảng chính khớp số bản ghi (vd. SVTrongDot 40, TepDinhKem 120, AuditLog 2522), 1690/1690 tệp; bản tạm đã xóa. Đường volume Docker (`TEP_VOLUME` → `TEP_VOLUME_DICH`, 38 tệp) khớp. Khôi phục đè `Upm` không có `GHI_DE=1`: từ chối, thoát 3, `Upm` không đổi.
- Chưa kiểm chứng: chạy đầy đủ stack `docker-compose.prod.yml` trên máy sạch, triển khai IIS, HTTPS, TLS với máy chủ SMTP thật của trường.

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
