# CLAUDE.md – UPM: Hệ thống Quản lý Đồ án tốt nghiệp (ĐATN) – UTC / UTC2

File này Claude Code tự đọc ở mỗi phiên. Giữ ngắn gọn; chi tiết nằm trong `docs/`.

## 1. Bối cảnh

Tên dự án/mã nguồn: **UPM** (solution `Upm.sln`, namespace `Upm.*`, thư mục gốc `upm/`). Thuật ngữ nghiệp vụ vẫn là ĐATN: giữ nguyên tên bảng như `DotDATN`, `DiemDATN` và lớp domain `DATNWorkflow`.

Hệ thống quản lý ĐATN cho Phân hiệu TP.HCM (UTC2) của Trường ĐH Giao thông Vận tải – **một cơ sở duy nhất** (24/11/2026: bỏ phân chia Hà Nội / TP.HCM vì quy chế như nhau; cơ chế `CoSoId` vẫn giữ trong code, xem §5.8): mở đợt, xét điều kiện giao ĐATN, đề tài & phân công GVHD/GVĐD, theo dõi tiến độ, nộp quyển & đọc duyệt, xét điều kiện bảo vệ, Hội đồng & bảo vệ, chấm điểm & chốt, sau bảo vệ, đơn từ & quyết định.

## 2. Tài liệu nguồn (đọc trước khi làm một phần mới)

| File | Dùng cho |
|---|---|
| `docs/dac-ta-nghiep-vu.html` | Đặc tả nghiệp vụ: actor, luật xét giao/bảo vệ, công thức điểm, **79 ngoại lệ (A01…G06)**, **test biên T01…T18**, câu hỏi mở O1…O9 |
| `docs/thiet-ke.md` | ERD dạng bảng (tên bảng/cột/kiểu/khóa – **nguồn chuẩn khi tạo entity**), máy trạng thái T01…T22, danh sách use case theo gói, câu hỏi BA mở (mục 4, gồm O10) |
| `docs/DATN-UTC-thiet-ke.drawio` | Bản vẽ gốc (BFD, UC, DFD, State, ERD) – chỉ mở khi `thiet-ke.md` thiếu thông tin |
| `docs/PROGRESS.md` | Nhật ký tiến độ – **cập nhật ở cuối mỗi phần** (quyết định thiết kế, quyết định tạm chờ BA, nợ kỹ thuật) |
| `docs/PHAN-QUYEN.md` | Ma trận vai trò × quyền, quyền hẹp (mục 1b Giáo vụ, 1c Lãnh đạo Khoa), quyền trên từng SV – **cập nhật khi thêm thao tác mới** |
| `docs/TRIEN-KHAI.md` | Triển khai: biến môi trường bắt buộc, migration có kiểm soát, sao lưu |
| `docs/DEMO.md` | Bộ dữ liệu demo (`Seed:Demo`), tài khoản, kịch bản trình diễn, cách tạo lại CSDL dev |
| `docs/HUONG-DAN-SU-DUNG.md`, `docs/BAO-CAO-SANG.md` | Hướng dẫn theo vai trò; báo cáo trạng thái cho người phụ trách |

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
  /Upm.Api.IntegrationTests  test API với SQL Server thật (Testcontainers), host dùng chung (SharedApiFixture)
  /Upm.Api.ConfigTests     API môi trường Production bằng appsettings.json THẬT, chỉ thêm connection string (tiến trình riêng)
  /Upm.Perf.Tests          đo hiệu năng 5.000 SV (chạy tay, Release)
/web                    Angular (Angular CLI)
  /src/app/core      auth, interceptor, guard, layout, ICurrentUser phía client
  /src/app/api       code sinh bởi ng-openapi-gen (KHÔNG sửa tay)
  /src/app/shared    component dùng chung (bảng server-side, TrangThaiTag, upload…), pipe, directive
  /src/app/features/<module>   mỗi module nghiệp vụ một thư mục, route lazy-load
  /e2e               Playwright E2E theo vai trò trên bộ demo (`npm run e2e`)
/docs
```

## 5. Quy tắc nghiệp vụ bắt buộc (không được vi phạm)

1. **Điểm & GPA luôn `decimal`** (C#) / `DECIMAL` (SQL) / chuỗi hoặc số đã làm tròn từ server (FE). **Cấm `double`/`float`**. Làm tròn `MidpointRounding.AwayFromZero` (half-up): GPA 2 chữ số (1,895 → 1,90), điểm thành phần & điểm ĐATN 1 chữ số. Mọi phép làm tròn đi qua một helper `LamTron` duy nhất.
2. **RuleSet gắn theo KHÓA sinh viên** (bảng `RuleSetKhoaHoc`), không theo đợt – giữ cơ chế này. **O2 đã chốt (23/11/2026, QĐ 2006/QĐ-ĐHGTVT; TT 56/2026 Điều 27): MỌI khóa (kể cả K66, K67+) = `UTC-2021`**; `UTC-2026` giữ bản ghi nhưng `DaVoHieu = 1` (không gán khóa được). Mỗi lần xét lưu `RuleVersion` + snapshot (`XetDieuKien`, `XetDieuKienChiTiet`).
3. **Mọi thay đổi `SVTrongDot.TrangThai` chỉ đi qua `DATNWorkflow.Transition()`** – kiểm quyền + điều kiện, ghi `LichSuTrangThai` + `AuditLog`. Không gán `TrangThai` trực tiếp ở nơi khác.
4. Ngưỡng/tham số **không hard-code**: lấy từ `RuleSet` / `ThamSoBoMon` / `ThamSoDaoVan` (10 TC, 1,90, 2,00, 5,5, trọng số QT/HĐ, ngưỡng đạo văn, số ngày sửa gấp…). **O1 đã chốt (QĐ 2006/QĐ-ĐHGTVT): Điểm ĐATN = 0,4 × QT + 0,6 × BV cho toàn trường** – trọng số CHỈ ở `RuleSet.TrongSoQT` (HĐ = 1 − QT); `ThamSoBoMon` không có trọng số, Bộ môn không ghi đè.
5. Điểm ĐATN đạt khi **≥ 5,5** (D, D+ là KHÔNG ĐẠT với ĐATN dù học phần thường đạt từ 4,0).
6. Dữ liệu có `QuyetDinh` (đã gắn số QĐ, `DaKhoaDuLieu = 1`) thì khóa; sửa sau chốt chỉ Phòng ĐT, bắt buộc số QĐ + audit.
7. Phân quyền theo **phạm vi cơ sở → khoa → bộ môn** (`TaiKhoanVaiTro`), và theo **vai trò trên từng SV** (`PhanCong`, `ThanhVienHoiDong`). GVHD ≠ GVĐD trên cùng một SV (chặn cứng).
8. Bảng gốc có `CoSoId`: DotDATN, SVTrongDot, HoiDong, QuyetDinh, GiangVien, SinhVien, Khoa, PhongBaoVe, **LichHocKy** (thêm 23/11/2026: UTC và UTC2 có thể khác lịch học kỳ, mà ngày kết thúc học kỳ liền kề quyết định hạn hoãn bảo vệ D01). Bảng con KHÔNG thêm `CoSoId`; lọc theo cơ sở qua bảng gốc (vd PhieuDiem → LichBaoVe → HoiDong.CoSoId). Bảng gốc chỉ có `CoSoId` (DotDATN, PhongBaoVe): người có phạm vi KHOA thấy dòng của cơ sở chứa khoa (`ScopeFilter`). **Từ 24/11/2026 dữ liệu chỉ còn MỘT cơ sở (HCM, Id 2)**: seed/demo không có HN, tài khoản không có hậu tố cơ sở (`pdt`, `giaovu.ct`…), giao diện không hiện chọn/thẻ cơ sở khi chỉ có một. Giữ cột `CoSoId` và cơ chế cách ly; test kiểm cách ly bằng cơ sở PHỤ chỉ tạo trong test (`CoSoPhuKiemThu`: `pdt.phu`, `tbm.cau.phu`, `pdt.2coso`).
9. Nhóm 2–3 SV: một `DeTai` – nhiều SV, nhưng trạng thái, quyển, điểm tính **theo từng SV**.
10. **Mở lối cho vai trò bằng quyền HẸP, không cấp quyền rộng.** Không cấp `Dot.QuanLy` cho vai trò khác PĐT; khi một vai trò cần vào đợt, thêm quyền hẹp (hiện có `LichBaoVe.QuanLy` – Giáo vụ: lịch, hội đồng (xem), phòng; `HoiDong.DeXuat` – Lãnh đạo Khoa: đề xuất/sửa Hội đồng nháp, không duyệt; `LichHocKy.QuanLy` – PĐT: lịch học kỳ). Mỗi lần mở: `[CoQuyen]` từng endpoint, guard FE cho TỪNG route con, ẩn tab/nút ngoài phạm vi, test cả trường hợp **bị chặn 403**, cập nhật `docs/PHAN-QUYEN.md`.
11. **Lô xét (giao, bảo vệ) không bỏ qua hồ sơ im lặng**: mỗi hồ sơ của lô nằm trong kết quả, `Loi` (mã + lý do) hoặc `BoQua` (bỏ qua có chủ đích + lý do); danh sách đầy đủ, không cắt bớt; hiện ở màn hình kết quả cho PĐT. Seeder/job gọi lô phải xử lý `Loi`, không bỏ qua.
12. **Lịch học kỳ là dữ liệu** (bảng `LichHocKy`, PĐT nhập), không cấu hình. Mở đợt bắt buộc có ngày kết thúc học kỳ liền kề (`UPM_DOT_THIEU_LICH_HOC_KY`). Học kỳ hè có là «học kỳ liền kề» không: chờ BA (O10).

## 6. Quy ước code

- Tên bảng/cột/entity **đúng như `docs/thiet-ke.md`** (tiếng Việt không dấu, PascalCase). Enum lưu dạng chuỗi (`HasConversion<string>()`).
- Văn bản hiển thị cho người dùng: **tiếng Việt có dấu**. Tên biến, hàm, commit message: tiếng Anh hoặc tiếng Việt không dấu đều được nhưng phải nhất quán trong một file.
- API: REST, prefix `/api/v1`, lỗi trả `ProblemDetails` có `code` nghiệp vụ (vd. `UPM_A02_NO_QUA_10_TC`). Phân trang `page`, `pageSize`.
- Mỗi luật nghiệp vụ mới → có unit test, đặt tên test theo mã: `A03_No_dung_10_TC_van_duoc_giao()`.
- Angular: mọi component `standalone` + `ChangeDetectionStrategy.OnPush`; state bằng `signal`/`computed`, chuyển Observable sang signal bằng `toSignal`; không gọi HttpClient trực tiếp trong component – đi qua service sinh từ OpenAPI hoặc service của feature; mỗi feature có file `*.routes.ts` lazy-load; định dạng số/ngày theo locale `vi` (điểm hiển thị 1 chữ số thập phân, dấu phẩy).
- Không để TODO im lặng: phần chưa làm ghi vào `docs/PROGRESS.md` mục "Nợ kỹ thuật".
- Cấu hình: mọi giá trị production cần phải có **nguồn thật** – `appsettings.json` (giá trị không bí mật, có thể để trống có chủ đích) hoặc biến môi trường (bí mật, theo `docs/TRIEN-KHAI.md`). Không mặc định ngầm trong code (vd. Mailpit), không bơm giá trị production thiếu trong `UpmApiFactory` để test xanh; `Upm.Api.ConfigTests` bắt lỗi này. Giá trị chỉ cho dev đặt trong `appsettings.Development.json`.

## 7. Lệnh thường dùng

```
docker compose up -d                       # SQL Server + Mailpit
dotnet build                               # toàn solution
dotnet test                                # mọi test (Domain, Integration, ConfigTests – cần Docker cho Testcontainers)
dotnet ef migrations add <Ten> -p src/Upm.Infrastructure -s src/Upm.Api
dotnet run --project src/Upm.Api          # API (Swagger tại /swagger)
cd web && npm start                        # frontend (ng serve, http://localhost:4200, proxy /api sang API)
cd web && npm run gen:api                  # sinh service + model TS từ OpenAPI (ng-openapi-gen)
cd web && npm test                         # unit test Angular (test runner mặc định của Angular CLI)
cd web && npm run e2e                      # Playwright E2E: tự tạo CSDL UpmE2E_… + API + seed demo, tự xóa khi xong (cần Docker, cổng 5080 trống)
scripts\check-licenses.cmd                # kiểm giấy phép NuGet + npm theo scripts/license-policy.json (thoát 1 nếu vi phạm)
```

## 8. Cách làm việc mong muốn

- Bắt đầu mỗi phần: đọc `docs/PROGRESS.md`, rồi lập kế hoạch ngắn (file sẽ tạo/sửa, test sẽ viết) **trước khi** sửa code.
- Kết thúc mỗi phần: `dotnet build` + `dotnet test` (+ `npm run build`, `npm run lint`, `npm test` nếu đụng FE; `npm run e2e` khi đổi luồng giao diện; `npm run gen:api` khi thêm/sửa endpoint) đều xanh; cập nhật `docs/PROGRESS.md` (đã xong / quyết định thiết kế / nợ kỹ thuật); đề xuất commit message.
- Gặp mâu thuẫn giữa đặc tả và thiết kế: theo `dac-ta-nghiep-vu.html`, ghi lại vào PROGRESS.md mục "Câu hỏi cho BA".
- Kiểm tra kết quả lệnh (build, test, lint, format, check-licenses) bằng **EXIT CODE**, không bằng grep hoặc đọc output. Chỉ commit khi mọi lệnh trả exit code 0.
