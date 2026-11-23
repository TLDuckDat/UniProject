# Báo cáo sáng – BẢN VÁ v1.0.1 (23/11/2026)

## 00. Bản vá v1.0.1 – điều kiện triển khai (không tính năng mới)

Git tag **`v1.0.1`** (annotated) trên commit báo cáo này, nhánh `main`, cục bộ, **chưa push**.

| Mục | Commit | Kết quả |
|---|---|---|
| SMTP: bảo mật `Smtp__BaoMat` (None/StartTls/SslOnConnect, mặc định StartTls 587), đăng nhập `Smtp__User`/`Smtp__Password` chỉ từ biến môi trường, kiểm khi khởi động | `690bb30` | Production thiếu `Smtp__Host`, Port/From sai, User/Password lệch, hoặc mật khẩu qua None → API dừng ngay với thông báo nêu khóa; mật khẩu trong appsettings*.json → dừng ở mọi môi trường. Test: 7 luật + chọn chế độ (unit), gửi thật qua Mailpit (Testcontainers, không TLS, có/không đăng nhập), ConfigTests. `.env.prod.example`, compose bắt buộc `Smtp__Host`. |
| Sao lưu – khôi phục: `scripts/sao-luu.sh`, `khoi-phuc.sh`, `kiem-khoi-phuc.sh` | `04d91b4`, `.gitattributes` LF + quyền thực thi | **Kiểm thật**: sao lưu `Upm` → khôi phục sang CSDL tạm `UpmKhoiPhuc_<thời điểm>` + thư mục tạm: **24 bảng khớp số bản ghi, 1690/1690 tệp**, bản tạm tự xóa. Đường volume Docker 38/38 tệp. Ghi đè `Upm` không có `GHI_DE=1` bị từ chối (thoát 3), `Upm` không đổi. Quy trình, tần suất (hằng đêm + diễn tập hằng tháng), nơi lưu (≥ 2 nơi, một nơi ngoài máy chủ): TRIEN-KHAI mục 4. |

**Cổng trên code v1.0.1 (mọi lệnh exit 0):** `dotnet build`; `dotnet test` Domain **437/437**, ConfigTests **3/3**, Integration **330/330**; web lint, `format:check`, **43 file / 181 test**, build; E2E **18/18** (CSDL tự tạo/tự xóa, server chỉ còn `Upm`); kiểm demo trên `Upm` **61/61** tài khoản, **80/80** kiểm; `check-licenses` 0.

**Còn mở sau v1.0.1:** O10 (BA); thông tin SMTP thật của trường và thử TLS với máy chủ đó; đặt lịch sao lưu hằng đêm + nơi lưu ngoài máy chủ; chạy trọn stack `docker-compose.prod.yml` trên máy sạch, IIS, HTTPS; E2E trọn luồng một đợt bằng giao diện (nợ).

## 0. Bản chốt v1.0.0

Git tag **`v1.0.0`** (annotated) trên commit tài liệu cuối của nhánh `main`, cục bộ, **chưa push**. Không thêm tính năng mới trong lượt chốt.

**Cổng trên code cuối (23/11/2026, mọi lệnh exit 0):**

| Cổng | Kết quả |
|---|---|
| `dotnet build Upm.sln` | exit 0 |
| `dotnet test Upm.sln` | Domain **437/437**, ConfigTests **2/2** (API Production bằng appsettings.json thật), Integration **316/316** |
| Web | `npm run lint` 0 · `npm run format:check` 0 · `npm test` **43 file / 181 test** · `npm run build` 0 |
| E2E `npm run e2e` | **18/18**; CSDL tự tạo `UpmE2E_20261123184310_3888` và đã tự xóa (server chỉ còn `Upm`) |
| Kiểm demo (script một lần, ngoài repo) trên `Upm` | **61/61** tài khoản đăng nhập, **80/80** kiểm đạt |
| `scripts\check-licenses.cmd` | exit 0 (chỉ ngoại lệ đã duyệt) |

**Lượt chốt (23/11) đã làm:** `3c3c987` CLAUDE.md theo hiện trạng (bảng gốc `LichHocKy`, quyền hẹp, lô không bỏ qua im lặng, ConfigTests) → `8a9f29e` E2E tự quản CSDL (tên duy nhất, xóa kể cả khi lỗi; đã xóa `UpmE2ETam`) → `1217f6c` TRIEN-KHAI mục 2 «Cấu hình bắt buộc khi triển khai» + sửa thư mục lưu tệp trong image Docker → `741019e` test danh sách đợt không phụ thuộc trang + Prettier toàn web → commit báo cáo này.

**Phát hiện khi chốt (đã sửa):**
- Image API chạy người dùng `app` nhưng thư mục tệp mặc định `/app/App_Data/tep` thuộc root → **tải tệp lỗi ở production**; compose không có volume cho tệp → **mất tệp khi build lại**. Nay `Files__Root=/data/tep` trên volume `upm-tep-prod`; kiểm bằng container thật.
- Test Giáo vụ đỏ theo thứ tự chạy: CSDL test dùng chung có > 100 đợt, test kỳ vọng đợt nằm trong trang đầu. Nay tìm theo mã đợt (cùng sửa 2 kiểm «không thấy đợt cơ sở khác» vốn đạt vô nghĩa).
- 6 tệp web chưa đúng Prettier (từ trước) – đã định dạng; `format:check` thành gate xanh.

**Còn mở sau v1.0.0 (cần người phụ trách / BA):**
1. **O10** (`docs/thiet-ke.md` mục 4): ngày kết thúc học kỳ; học kỳ hè có là «học kỳ liền kề» không (đang tạm: không). PĐT nhập lịch thật ở «Lịch học kỳ» trước khi mở đợt.
2. **SMTP của trường**: đặt `Smtp__Host/Port/From`; nếu máy chủ bắt buộc TLS/đăng nhập thì cần bổ sung (nợ kỹ thuật).
3. Chưa kiểm: trọn stack `docker-compose.prod.yml` trên máy sạch, IIS thật, HTTPS, khôi phục sao lưu (TRIEN-KHAI mục 6).
4. E2E trọn luồng một đợt từ đầu bằng giao diện (nợ); bộ kiểm đạo văn tự động thật (hiện giả lập, tắt ở production).
5. npm audit dev-only còn cảnh báo (mục 4.6), không nâng major theo quy tắc.

Các mục dưới đây là lịch sử các phiên trước (giữ để tra cứu).


Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` («KẾ HOẠCH CHẠY TỰ ĐỘNG – PHIÊN 2», «Quyết định thiết kế», «Vấn đề mở», «Nợ kỹ thuật»). Hướng dẫn theo vai trò: `docs/HUONG-DAN-SU-DUNG.md`. Bộ dữ liệu demo và kịch bản: `docs/DEMO.md`.

## 1. Trạng thái các mục yêu cầu

| Mục | Trạng thái | Commit | Ghi chú |
|---|---|---|---|
| 1. Hiệu năng xét giao (lô 500) | **Xong, ĐẠT** | `7d8d3f2`, `ca55a91` | 5.012 hồ sơ: **35,3 s** (mục tiêu < 120 s) |
| 1. Hiệu năng xét bảo vệ | **Quyết định: chấp nhận hiện trạng** | `881975a` | Mục tiêu harness đổi thành 360 s (lý do trong PROGRESS). Số đo **292,3 s** (5.008 hồ sơ). Hướng tối ưu để dành, KHÔNG cài đặt |
| 2. Bộ dữ liệu demo (`Seed:Demo`) | **Xong** | `b6c384f` | 1 đợt mỗi cơ sở (HN, HCM), 40 SV, đi qua service/workflow, idempotent. `docs/DEMO.md` |
| 2. Kiểm bộ demo trên `Upm` (23/11) | **Xong, 80/80** | (commit tài liệu) | 61/61 tài khoản đăng nhập được; 19 điểm kịch bản theo vai trò đều đúng, gồm Giáo vụ xếp lịch, Lãnh đạo Khoa đề xuất HĐ, PĐT lịch học kỳ, 65HN107/108 ở HOAN_BAO_VE |
| Lịch học kỳ là dữ liệu | **Xong** | `b31cb4b` | Bảng `LichHocKy` theo cơ sở + trang PĐT `/lich-hoc-ky` (quyền hẹp `LichHocKy.QuanLy`, AuditLog). Bỏ appsettings. Mở đợt thiếu học kỳ liền kề → `UPM_DOT_THIEU_LICH_HOC_KY`. Câu hỏi BA **O10** |
| Test cấu hình thật | **Xong** | `bd34ad5` | `tests/Upm.Api.ConfigTests`: API Production bằng appsettings.json thật, chỉ thêm connection string. Phát hiện và sửa: SMTP ngầm dùng Mailpit, đạo văn giả lập bật ở production. Bảng rà soát `UpmApiFactory` trong PROGRESS |
| Lãnh đạo Khoa đề xuất Hội đồng – quyền hẹp `HoiDong.DeXuat` | **Xong** | `4f60b53` | Vào đợt chỉ thấy Hội đồng; tạo/sửa/thay thành viên khi nháp; không duyệt; 15 thao tác khác 403 (test); E2E 2 test |
| Lỗi 65HN107/108 kẹt DA_NOP_QUYEN | **Xong – nguyên nhân gốc** | `3ad5003` | Thiếu `LichHocKy` trong appsettings (UPM_LICH_HOC_KY_THIEU); test factory che lỗi; seeder bỏ qua lỗi lô. Sửa cấu hình (quyết định tạm, chờ BA), test đỏ→xanh, nguyên tắc «lô không bỏ qua im lặng» (BoQua có lý do, hết giới hạn 200 lỗi, hiện ở tab PĐT) |
| Giáo vụ xếp lịch – quyền hẹp `LichBaoVe.QuanLy` | **Xong** | `f8ff48f` | Không cấp DotQuanLy. Vào đợt chỉ thấy lịch – hội đồng – phòng; 14 thao tác khác của đợt 403 (test). Endpoint SV chờ xếp riêng; phạm vi khoa thấy phòng của cơ sở. Guard FE từng route, E2E |
| CSDL dev `Upm` | **Đã tạo lại** | (không có commit code) | Xóa `Upm`, `UpmDemo2`–`5`, `UpmE2EV` (được phép một lần); tạo lại bằng migration + Seed:Demo. Named volume `upm_upm-sqlserver-data`; cách reset đúng trong `docs/DEMO.md` |
| 3. E2E trình duyệt | **Một phần** | `5b7f553`, `49fd4f5`, `ac0e610`, `f8ff48f`, `4f60b53`, `8a9f29e` | **18/18** đạt (23/11, bản chốt), E2E tự tạo và tự xóa CSDL mỗi lần chạy: bản cuối, làm lại, quyết định, Giáo vụ xếp lịch, LĐK đề xuất HĐ. **Chưa có**: trọn luồng một đợt từ đầu bằng giao diện (nợ, mục 6) |
| 3. Luồng làm lại | **Xong (giao diện + E2E)** | `d4a3598`, `ac0e610` | SV đăng ký từ «Hồ sơ ĐATN của tôi» khi có đợt mở cùng cơ sở, hiện điều kiện G04 và lý do nếu không được. PĐT xem hồ sơ làm lại của đợt, có liên kết hồ sơ cũ. Test FE và E2E |
| 4. Báo cáo này | **Xong** | (commit cuối) | |
| 5. Giới hạn tải tệp (Khoa) | **Đã chốt** | (trước đó) | 100 MB quyển (gồm BanSuaSauBV), 20 MB tệp khác |
| 5. npm audit | **Xong, có phần còn lại** | `9d5189c` | Runtime (`--omit=dev`): **0**. Dev: **37** (18 moderate, 19 high), không nâng major (mục 4.6) |
| 6. Checklist còn lại (15.1, 15.5) | **Một phần** | | 15.5: hướng dẫn theo vai trò đã cập nhật (có cả bản cuối). 15.1: xem mục 3 |

### 1.1 Các commit phiên này (theo thứ tự)

`881975a` perf: mục tiêu harness xét bảo vệ 360 s → `b6c384f` bộ demo Seed:Demo → `49fd4f5` giao diện bản cuối + hàng đợi phiên bản mới nhất + E2E demo → commit tài liệu cuối phiên (PROGRESS, DEMO, PHAN-QUYEN, HUONG-DAN, báo cáo này).

Trước đó trong cùng chuỗi: `9d5189c` npm audit fix + ECharts 6.1.0, `5b7f553` E2E quyết định, `04d8a7d` báo cáo phiên 3.

Phiên 22/11/2026 (làm lại và kiểm demo): `d4a3598` backend làm lại và client sinh từ OpenAPI; `ac0e610` giao diện làm lại và E2E; `843090d` sửa tab Quyển không tải lại khi đổi đợt (lỗi E2E phát hiện); commit tài liệu (DEMO, PROGRESS, báo cáo này).

Phiên 22/11/2026 (tiếp): `aa70a42` tài liệu kiểm demo → `3ad5003` sửa gốc 65HN107/108 + nguyên tắc lô không bỏ qua im lặng → `f8ff48f` quyền hẹp Giáo vụ xếp lịch → commit tài liệu (DEMO, PROGRESS, báo cáo này).

Phiên 23/11/2026: `0cb44f8` tài liệu demo → `b31cb4b` lịch học kỳ là dữ liệu → `bd34ad5` test cấu hình thật + nguồn thật SMTP/đạo văn → `4f60b53` quyền hẹp Lãnh đạo Khoa → commit tài liệu cuối (DEMO, báo cáo này).

## 2. Test và cổng đã chạy (bản chốt 23/11/2026 – xem mục 0)

- `dotnet build Upm.sln`: exit 0.
- `dotnet test Upm.sln --no-build`: exit 0. **Domain 437/437**, **ConfigTests 2/2** (cấu hình thật), **Integration 316/316** (khoảng 9 phút; Docker Desktop chạy cho Testcontainers).
- Web: `npm run lint` exit 0; `npm run format:check` exit 0; `npm test` exit 0, **43 file / 181 test** đạt; `npm run build` exit 0.
- E2E trình duyệt: `npm run e2e` exit 0, **18/18** đạt; CSDL `UpmE2E_…` tự tạo và tự xóa (kiểm thêm: lần chạy lỗi cố ý cũng xóa CSDL).
- Kiểm demo một lần (script ngoài repo) trên CSDL `Upm`: đăng nhập **61/61** tài khoản; **80/80** kiểm đạt.
- `scripts\check-licenses.cmd`: exit 0 (23/11; chỉ các ngoại lệ đã duyệt).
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

1. ~~CSDL dev `Upm` chưa được tạo lại~~ **ĐÃ XỬ LÝ (22/11)**: theo cho phép một lần, đã xóa `Upm`, `UpmDemo2`–`UpmDemo5`, `UpmE2EV` (không đụng container/volume) và tạo lại `Upm` bằng migration + `Seed:Demo`. SQL Server dùng named volume `upm_upm-sqlserver-data`; lần `down -v` trước đó nhiều khả năng chạy ở thư mục/tên project khác (container vẫn tạo ngày 08/11). Ngày 23/11 đã xóa thêm `UpmDemo6`, `UpmE2EGv`, `UpmE2E` (không cấu hình nào dùng `UpmE2E`). Ngày 23/11 xóa thêm `UpmE2ETam`; E2E nay tự tạo/xóa CSDL riêng. **Trên server chỉ còn `Upm`.**
2. ~~Giáo vụ không vào được xếp lịch~~ **ĐÃ XỬ LÝ (`f8ff48f`)**. ~~Lãnh đạo Khoa chưa vào được trang Hội đồng~~ **ĐÃ XỬ LÝ (`4f60b53`)** bằng quyền hẹp `HoiDong.DeXuat`.
3. **E2E từ đầu bằng giao diện chưa có**: mở đợt → xét giao → đề tài → phân công → QĐ → mốc và quyển → bảo vệ → chốt. Các bước này được kiểm qua service trong `DemoDataSeederTests` (SQL Server thật), chưa có test trình duyệt đi từ đầu.
4. **Xét bảo vệ 292 s** (mục tiêu mới 360 s). Hướng tối ưu để dành: `DATNWorkflow.Transition` nhận ngữ cảnh bằng chứng nạp sẵn theo lô. Chỉ mở lại khi quy mô hoặc mục tiêu thay đổi.
5. **Hai `UpmApiFactory` trong cùng tiến trình test làm lẫn job Hangfire.** Test demo đã chuyển vào fixture dùng chung. Nguyên nhân gốc chưa xác định sâu; kiểm tra lại nếu thêm fixture thứ hai.
6. **DA_BAO_VE không lưu lại được** trong luồng hiện tại: T17 chỉ chạy trong thao tác chốt. Hội đồng chưa chốt giữ hồ sơ ở DUOC_BAO_VE. Đây là hành vi đúng của workflow; bộ demo không ép trạng thái này.
7. **Đơn tiến độ** (xin dừng, gia hạn) của bộ demo không có màn hình duyệt của bộ môn; xử lý qua API `POST /api/v1/tien-do/don/{id}/duyet`. Đơn C03 (`DonTuTongQuat`) chưa vào bộ demo.
8. **IIS chưa kiểm trên máy thật** (413 khi vượt Content-Length, 404.13, `IISServerOptions`).
9. **Bộ tích hợp chưa chạy trong container Linux** (cần Docker socket và cấu hình Testcontainers).
10. **npm audit (dev, 37 cảnh báo)**: `@angular/cli` 16 và `angular-eslint` 18 là gợi ý fix major; `vitest`, `vite`, `fdir`, `@angular/build` chưa có bản vá trong dải. `typescript-eslint`: kết quả audit mâu thuẫn giữa 8.59.2 và 8.73.0, giữ 8.59.2. Chi tiết mục 4.6.
11. ~~65HN107/108 không chuyển HOAN_BAO_VE~~ **ĐÃ XỬ LÝ (`3ad5003`)**; lịch học kỳ nay là bảng `LichHocKy` (`b31cb4b`). **Cần BA trả lời O10** (`docs/thiet-ke.md` mục 4): ngày kết thúc từng học kỳ, và học kỳ hè có tính là «học kỳ liền kề» không (đang tạm: không).
12. **Production phải đặt `Smtp__Host`** (appsettings.json để trống có chủ đích; thiếu thì email nhắc việc vào hàng đợi với lỗi rõ ràng). `Quyen:DaoVanTuDong=false` ở production vì bộ kiểm đạo văn tự động hiện là giả lập.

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
- O10: ngày kết thúc học kỳ (bảng `LichHocKy`, seed tạm HK1 → 31/01, HK2 → 30/06, hè → 31/08) và học kỳ hè có là «học kỳ liền kề» không.
- SMTP của trường cho production (`Smtp__Host`, `Smtp__Port`, `Smtp__From`).
- Đơn cũ (đổi GVHD, đổi đề tài, hoãn bảo vệ, vắng, khiếu nại, phúc khảo) chưa chuyển sang khung chung; cần cấu hình bước duyệt từng loại.
- Quyết định tạo ở trạng thái đã ban hành (`DaKhoaDuLieu = true`) khi tạo qua API với số; giao diện PĐT tạo nháp trước, ban hành sau. Cần xác nhận quy trình.
- G05 hạ hạng và RuleSet K67+ chờ quy chế UTC-2026. K66 tạm dùng RuleSet UTC-2021 (O2).
- Dashboard Lãnh đạo Khoa, Trưởng BM (14.2): chưa làm.

## 6. Nợ chưa làm (chi tiết trong PROGRESS «Nợ kỹ thuật»)

- 13.4: chuyển đơn cũ; đính kèm và nhắc hạn đơn; job tự quay lại khi hết hạn tạm dừng.
- Bộ kiểm đạo văn tự động thật (hiện giả lập, tắt ở production).
- 13.6: nhiều tệp đính kèm; nhắc hạn liêm chính.
- 14.2: dashboard Lãnh đạo Khoa, Trưởng BM.
- 15.1: E2E trọn luồng một đợt từ đầu bằng giao diện (đã ghi nợ, để sau).
- 15.4: IIS thật; bộ tích hợp trong Linux; giá trị mặc định giới hạn tải tệp ở bốn chỗ (`TepOptions`, `appsettings.json`, script nginx, compose) phải đổi tay đồng bộ; sao lưu và khôi phục; HTTPS.
- Nhật ký hệ thống (AuditLog) chưa có màn hình xem.

## 7. Danh sách việc trước khi demo/triển khai (mới nhất)

Những gì còn thiếu để chạy thật ở trường:

**Quyết định (cần người phụ trách)**
- [x] Khoa xác nhận 100 MB (quyển, gồm BanSuaSauBV) và 20 MB (tệp khác).
- [x] BA xác nhận nút «Đẩy xét» không đổi trạng thái.
- [x] Chấp nhận hiện trạng xét bảo vệ (292 s), mục tiêu harness 360 s.
- [x] Tạo lại CSDL dev `Upm` với bộ demo (22/11, mục 4.1).
- [x] Xóa CSDL thử `UpmDemo6`, `UpmE2E`, `UpmE2EGv` (23/11).
- [x] Xóa `UpmE2ETam`; E2E tự quản CSDL (23/11).
- [x] Màn hình đăng ký làm lại và hồ sơ làm lại của PĐT (xong 22/11).
- [x] Giáo vụ xếp lịch từ giao diện bằng quyền hẹp `LichBaoVe.QuanLy` (22/11).
- [x] Lãnh đạo Khoa đề xuất Hội đồng từ giao diện (quyền hẹp, 23/11).
- [x] Nguyên nhân 65HN107/108 (thiếu `LichHocKy`) đã sửa (22/11).
- [ ] BA trả lời O10; PĐT nhập lịch học kỳ thật ở «Lịch học kỳ» trước khi mở đợt (mục 4.11).
- [ ] Đặt `Smtp__Host/Port/From` của trường trong `.env.prod` (mục 4.12).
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
- [x] Chạy `npm run e2e` trên CSDL demo mới: 14/14 (22/11, `UpmDemo5`).
- [ ] Chạy `dotnet test` trên máy demo; chạy `dotnet test tests/Upm.Perf.Tests -c Release` để có số đo trên phần cứng đó.
- [ ] Thử tay luồng một đợt từ đầu bằng giao diện (mở đợt → xét giao → đề tài → phân công → quyết định → quyển → đọc duyệt → bảo vệ → chốt → bản cuối) với dữ liệu thật. E2E chưa có luồng này.
- [x] Luồng làm lại: có giao diện và E2E (22/11). Vẫn nên thử tay một lần trên máy demo.
- [ ] Thử tải tệp sát giới hạn (100 MB và 20 MB) qua nginx và qua IIS.
- [ ] Chạy bộ tích hợp trong container Linux nếu triển khai bằng Linux.

**Tài liệu**
- [ ] Rà `docs/HUONG-DAN-SU-DUNG.md` với người dùng từng vai trò; rà `docs/DEMO.md` với kịch bản trình diễn.

## 8. Việc cần làm khi thức dậy

1. Gửi BA câu hỏi O10 (ngày kết thúc học kỳ; học kỳ hè có là «học kỳ liền kề» không) – `docs/thiet-ke.md` mục 4.
2. Chuẩn bị SMTP của trường (mục 4.12; `docs/TRIEN-KHAI.md` mục 2).
3. Chọn hướng xét bảo vệ: giữ 292 s (đã chấp nhận) hay mở lại tối ưu khi cần (mục 4.4).
4. Xem các commit `881975a` … commit tài liệu cuối phiên trước khi push. Không push trong phiên này.
5. Chạy thử trên trình duyệt: `/quyen` (bản cuối: SV nộp, GVHD xác nhận), `/thu-vien`, `/quan-ly-pdt/quyet-dinh`, `/quan-ly-pdt/liem-chinh`, và kịch bản trong `docs/DEMO.md`.
6. Kiểm IIS (mục 4.8) nếu trường dùng Windows Server.
