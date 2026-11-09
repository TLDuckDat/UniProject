# CLAUDE.md – UPM: Hệ thống Quản lý Đồ án tốt nghiệp (ĐATN) – UTC / UTC2

File này Claude Code tự đọc ở mỗi phiên. Giữ ngắn gọn; chi tiết nằm trong `docs/`.

## 1. Bối cảnh

Tên dự án/mã nguồn: **UPM** (solution `Upm.sln`, namespace `Upm.*`, thư mục gốc `upm/`). Thuật ngữ nghiệp vụ vẫn là ĐATN: giữ nguyên tên bảng như `DotDATN`, `DiemDATN` và lớp domain `DATNWorkflow`.

Hệ thống quản lý ĐATN cho Trường ĐH Giao thông Vận tải (UTC – Hà Nội) và Phân hiệu TP.HCM (UTC2): mở đợt, xét điều kiện giao ĐATN, đề tài & phân công GVHD/GVĐD, theo dõi tiến độ, nộp quyển & đọc duyệt, xét điều kiện bảo vệ, Hội đồng & bảo vệ, chấm điểm & chốt, sau bảo vệ, đơn từ & quyết định.

## 2. Tài liệu nguồn (đọc trước khi làm một phần mới)

| File | Dùng cho |
|---|---|
| `docs/dac-ta-nghiep-vu.html` | Đặc tả nghiệp vụ: actor, luật xét giao/bảo vệ, công thức điểm, **79 ngoại lệ (A01…G06)**, **test biên T01…T18**, câu hỏi mở O1…O9 |
| `docs/thiet-ke.md` | ERD dạng bảng (tên bảng/cột/kiểu/khóa – **nguồn chuẩn khi tạo entity**), máy trạng thái T01…T22, danh sách use case theo gói |
| `docs/DATN-UTC-thiet-ke.drawio` | Bản vẽ gốc (BFD, UC, DFD, State, ERD) – chỉ mở khi `thiet-ke.md` thiếu thông tin |
| `docs/PROGRESS.md` | Nhật ký tiến độ – **cập nhật ở cuối mỗi phần** |

Khi trích dẫn yêu cầu trong code/comment/test, ghi mã: ví dụ `// A07: trễ tiến độ, chưa có điểm TTTN → cộng TC TTTN`.

## 3. Công nghệ

- Backend: **ASP.NET Core Web API (.NET 10 LTS; chấp nhận .NET 8 nếu máy chỉ có bản này)**, EF Core + **SQL Server**, FluentValidation, Serilog, Hangfire (job nền), xUnit + Testcontainers (SQL Server) cho integration test.
- Frontend: **Angular (bản ổn định mới nhất, TypeScript strict)** – standalone components, **signals** cho state, control flow mới (`@if`, `@for`), `inject()`; Angular Router (lazy load theo feature), HttpClient + functional interceptors, **Typed Reactive Forms**; UI **NG-ZORRO** (Ant Design cho Angular, locale `vi_VN`) + Angular CDK; client/kiểu API sinh từ OpenAPI bằng **`ng-openapi-gen`**. Không dùng NgModule cho code mới, không dùng NgRx (signals + service là đủ).
- Hạ tầng dev: `docker compose` (SQL Server, Mailpit để xem email). File đính kèm lưu qua interface `IFileStorage` (mặc định ổ đĩa local).
- PDF: **PDFsharp-MigraDoc 6.2.4 (MIT)** qua interface `IPdfRenderer` (Application); font Noto Sans nhúng trong assembly (SIL OFL 1.1). **Không dùng QuestPDF** (Community loại trừ khu vực công) và **không nâng PDFsharp-MigraDoc lên 6.5.0** (khai báo AGPL-3.0).
- Không dùng thư viện có giấy phép thương mại bắt buộc (vd. MediatR ≥ 13, FluentAssertions ≥ 8, AutoMapper ≥ 15). Dùng service thường + mapping tay / Mapster.

## 4. Cấu trúc thư mục

```
/src
  /Upm.Domain          entity, enum, value object, domain service THUẦN (không phụ thuộc EF)
    /Rules              rule engine: XetGiao (G1–G3), XetBaoVe (K1–K6), TinhDiem, LamTron
    /Workflow           DATNWorkflow – máy trạng thái SVTrongDot (T01–T22)
  /Upm.Application     use case service, DTO, validator, interface (IFileStorage, IClock, IQldtGateway…)
  /Upm.Infrastructure  EF Core DbContext, cấu hình bảng, migration, repository, adapter ngoài, Hangfire job
  /Upm.Api             controller, auth, phân quyền, OpenAPI, middleware lỗi (ProblemDetails)
/tests
  /Upm.Domain.Tests        unit test luật & workflow (bắt buộc cho mọi luật)
  /Upm.Api.IntegrationTests  test API với SQL Server thật (Testcontainers)
/web                    Angular (Angular CLI)
  /src/app/core      auth, interceptor, guard, layout, ICurrentUser phía client
  /src/app/api       code sinh bởi ng-openapi-gen (KHÔNG sửa tay)
  /src/app/shared    component dùng chung (bảng server-side, TrangThaiTag, upload…), pipe, directive
  /src/app/features/<module>   mỗi module nghiệp vụ một thư mục, route lazy-load
/docs
```

## 5. Quy tắc nghiệp vụ bắt buộc (không được vi phạm)

1. **Điểm & GPA luôn `decimal`** (C#) / `DECIMAL` (SQL) / chuỗi hoặc số đã làm tròn từ server (FE). **Cấm `double`/`float`**. Làm tròn `MidpointRounding.AwayFromZero` (half-up): GPA 2 chữ số (1,895 → 1,90), điểm thành phần & điểm ĐATN 1 chữ số. Mọi phép làm tròn đi qua một helper `LamTron` duy nhất.
2. **RuleSet gắn theo KHÓA sinh viên** (bảng `RuleSetKhoaHoc`), không theo đợt. K64–K65 (và khóa cũ) = `UTC-2021`; K67+ = `UTC-2026`; K66 tạm `UTC-2021` (O2). Mỗi lần xét lưu `RuleVersion` + snapshot (`XetDieuKien`, `XetDieuKienChiTiet`).
3. **Mọi thay đổi `SVTrongDot.TrangThai` chỉ đi qua `DATNWorkflow.Transition()`** – kiểm quyền + điều kiện, ghi `LichSuTrangThai` + `AuditLog`. Không gán `TrangThai` trực tiếp ở nơi khác.
4. Ngưỡng/tham số **không hard-code**: lấy từ `RuleSet` / `ThamSoBoMon` / `ThamSoDaoVan` (10 TC, 1,90, 2,00, 5,5, trọng số QT/HĐ, ngưỡng đạo văn, số ngày sửa gấp…).
5. Điểm ĐATN đạt khi **≥ 5,5** (D, D+ là KHÔNG ĐẠT với ĐATN dù học phần thường đạt từ 4,0).
6. Dữ liệu có `QuyetDinh` (đã gắn số QĐ, `DaKhoaDuLieu = 1`) thì khóa; sửa sau chốt chỉ Phòng ĐT, bắt buộc số QĐ + audit.
7. Phân quyền theo **phạm vi cơ sở → khoa → bộ môn** (`TaiKhoanVaiTro`), và theo **vai trò trên từng SV** (`PhanCong`, `ThanhVienHoiDong`). GVHD ≠ GVĐD trên cùng một SV (chặn cứng).
8. Bảng gốc có `CoSoId`: DotDATN, SVTrongDot, HoiDong, QuyetDinh, GiangVien, SinhVien, Khoa, PhongBaoVe. Bảng con KHÔNG thêm `CoSoId`; lọc theo cơ sở qua bảng gốc (vd PhieuDiem → LichBaoVe → HoiDong.CoSoId).
9. Nhóm 2–3 SV: một `DeTai` – nhiều SV, nhưng trạng thái, quyển, điểm tính **theo từng SV**.

## 6. Quy ước code

- Tên bảng/cột/entity **đúng như `docs/thiet-ke.md`** (tiếng Việt không dấu, PascalCase). Enum lưu dạng chuỗi (`HasConversion<string>()`).
- Văn bản hiển thị cho người dùng: **tiếng Việt có dấu**. Tên biến, hàm, commit message: tiếng Anh hoặc tiếng Việt không dấu đều được nhưng phải nhất quán trong một file.
- API: REST, prefix `/api/v1`, lỗi trả `ProblemDetails` có `code` nghiệp vụ (vd. `UPM_A02_NO_QUA_10_TC`). Phân trang `page`, `pageSize`.
- Mỗi luật nghiệp vụ mới → có unit test, đặt tên test theo mã: `A03_No_dung_10_TC_van_duoc_giao()`.
- Angular: mọi component `standalone` + `ChangeDetectionStrategy.OnPush`; state bằng `signal`/`computed`, chuyển Observable sang signal bằng `toSignal`; không gọi HttpClient trực tiếp trong component – đi qua service sinh từ OpenAPI hoặc service của feature; mỗi feature có file `*.routes.ts` lazy-load; định dạng số/ngày theo locale `vi` (điểm hiển thị 1 chữ số thập phân, dấu phẩy).
- Không để TODO im lặng: phần chưa làm ghi vào `docs/PROGRESS.md` mục "Nợ kỹ thuật".

## 7. Lệnh thường dùng

```
docker compose up -d                       # SQL Server + Mailpit
dotnet build                               # toàn solution
dotnet test                                # mọi test
dotnet ef migrations add <Ten> -p src/Upm.Infrastructure -s src/Upm.Api
dotnet run --project src/Upm.Api          # API (Swagger tại /swagger)
cd web && npm start                        # frontend (ng serve, http://localhost:4200, proxy /api sang API)
cd web && npm run gen:api                  # sinh service + model TS từ OpenAPI (ng-openapi-gen)
cd web && npm test                         # unit test Angular (test runner mặc định của Angular CLI)
scripts\check-licenses.cmd                # kiểm giấy phép NuGet + npm theo scripts/license-policy.json (thoát 1 nếu vi phạm)
```

## 8. Cách làm việc mong muốn

- Bắt đầu mỗi phần: đọc `docs/PROGRESS.md`, rồi lập kế hoạch ngắn (file sẽ tạo/sửa, test sẽ viết) **trước khi** sửa code.
- Kết thúc mỗi phần: `dotnet build` + `dotnet test` (+ `npm run build`, `npm run lint`, `npm test` nếu đụng FE) đều xanh; cập nhật `docs/PROGRESS.md` (đã xong / quyết định thiết kế / nợ kỹ thuật); đề xuất commit message.
- Gặp mâu thuẫn giữa đặc tả và thiết kế: theo `dac-ta-nghiep-vu.html`, ghi lại vào PROGRESS.md mục "Câu hỏi cho BA".
- Kiểm tra kết quả lệnh (build, test, lint, format, check-licenses) bằng **EXIT CODE**, không bằng grep hoặc đọc output. Chỉ commit khi mọi lệnh trả exit code 0.
