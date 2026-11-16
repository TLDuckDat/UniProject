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
```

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

Windows Server (IIS hoặc Docker Desktop): dùng cùng Dockerfile; hoặc publish API (`dotnet publish src/Upm.Api -c Release`) đặt sau IIS (ASP.NET Core Module) và phục vụ `web/dist/web/browser` bằng IIS với URL Rewrite cho fallback SPA và reverse proxy `/api` sang API.

## 6. Kiểm chứng đã thực hiện

- `docker build -f Dockerfile.api` (ghi tại `upm-api:verify`): thành công.
- Chạy image API ở `ASPNETCORE_ENVIRONMENT=Production` với CSDL dev: `/api/v1/ping` 200, `/health` 200.
- `docker build -f web/Dockerfile` (ghi tại `upm-web:verify`): thành công (npm ci + build production + nginx).
- Chạy image web cùng mạng với một container giả tên `api`: trang gốc 200, mọi đường dẫn SPA trả `index.html` (200), `/api/...` được proxy (502 vì giả lập không phục vụ API).
- Chưa kiểm chứng: chạy đầy đủ stack `docker-compose.prod.yml` trên máy sạch, khôi phục sao lưu, triển khai IIS, HTTPS.

## 7. Lưu ý vận hành

- Hangfire cần CSDL khi khởi động: API không chạy được nếu chuỗi kết nối sai (đây là hành vi có sẵn, không phải lỗi đóng gói).
- Nginx phân giải tên `api` lúc khởi động: chỉ chạy được khi service `api` đã có trong cùng mạng (như compose).
