# Bộ dữ liệu demo (Đợt demo HK1 2026–2027)

Bộ dữ liệu này dành cho trình diễn và kiểm thử trên máy phát triển. Chỉ chạy ở môi trường **Development**, bật bằng cấu hình `Seed:Demo = true` (mặc định `false` trong `appsettings.Development.json`). Đặt biến môi trường `Seed__Demo=true` hoặc sửa tệp cấu hình rồi khởi động API. Bộ này cần dữ liệu mẫu (`Database:SeedSampleData = true`, mặc định ở Development).

Mật khẩu chung của mọi tài khoản demo: `Upm@123456` (chỉ môi trường phát triển).

## Chạy và làm lại

- Lần đầu: khởi động API có `Seed:Demo=true`. Bộ dữ liệu tạo một đợt ở cơ sở TP.HCM (UTC2 – cơ sở duy nhất từ 24/11/2026, bỏ phân chia HN/HCM), 20 sinh viên. MSSV dạng UTC2 10 số `{khóa}51{ngành}{STT}`; SV mẫu/demo dùng dải STT 9xxx để không trùng SV thật.
- Chạy lại: nếu bộ đã đầy đủ thì bỏ qua (không nhân đôi). Nếu một lần chạy bị lỗi giữa chừng, API báo «đang dở dang»; nếu lượt xét giao hoặc xét bảo vệ trong bộ demo có hồ sơ không được xét ngoài ca thiết kế, seed dừng và nêu mã SV, mã lỗi (không bỏ qua im lặng). Tạo lại CSDL theo mục «Tạo lại CSDL dev» rồi chạy lại.
## Tạo lại CSDL dev

SQL Server trong `docker-compose.yml` lưu dữ liệu ở **named volume** `upm-sqlserver-data`; với tên project `upm` (khai báo `name: upm` trong tệp), volume thật là **`upm_upm-sqlserver-data`**, gắn vào `/var/opt/mssql` của container `upm-sqlserver`. Không có bind mount: xóa thư mục trên máy không xóa dữ liệu.

- **Cách 1 – chỉ tạo lại CSDL `Upm` (khuyên dùng, không đụng CSDL khác):** dừng API, chạy `docker exec upm-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Upm@Dev12345" -C -Q "ALTER DATABASE [Upm] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [Upm];"`, rồi khởi động API Development với `Seed__Demo=true` (`Database:MigrateOnStartup=true` tạo lại bảng bằng migration, seed mẫu rồi bộ demo). Cách này đã dùng ngày 22/11/2026.
- **Cách 2 – xóa cả volume (mất MỌI CSDL trên server dev):** chạy **trong thư mục gốc repo** (nơi có `docker-compose.yml`): `docker compose down -v` rồi `docker compose up -d`. Kiểm bằng `docker volume ls`: volume `upm_upm-sqlserver-data` phải biến mất rồi được tạo lại, và `docker inspect upm-sqlserver --format "{{.Created}}"` phải là thời điểm mới. Chạy lệnh ở thư mục khác (hoặc với `-p` khác) sẽ KHÔNG xóa volume này – đây là lý do trước 22/11/2026 CSDL `Upm` vẫn còn dữ liệu cũ dù đã chạy `down -v`.

- Bộ này ghi dữ liệu qua đúng service và workflow với tài khoản thật (kiểm quyền như khi đăng nhập). Dữ liệu nguồn (sinh viên, bảng điểm, danh mục) ghi thẳng như seed mẫu.

## Tài khoản theo vai trò

| Vai trò | Tài khoản | Ghi chú |
|---|---|---|
| Quản trị | `admin` | Toàn hệ thống |
| Phòng Đào tạo | `pdt` | Ghi nhận QĐ, chốt điểm, liêm chính, mở phiên |
| Lãnh đạo Khoa CT | `ldk.ct` | Đề xuất hội đồng |
| Giáo vụ | `giaovu.ct` | Xếp lịch bảo vệ |
| Trưởng bộ môn | `tbm.cau`, `tbm.duong` | Duyệt đề tài, phân công, xử lý đơn |
| Giảng viên GVHD | `gv001` (CAU), `gv002` (DUONG), `gv004` (CAU) | Ý kiến, nhận xét báo cáo, xác nhận bản cuối |
| Giảng viên GVĐD | `gv003`, `gv005` | Đọc duyệt quyển |
| Thành viên hội đồng | `gv003`, `gv007`, `gv008` (HĐ-A); `gv008`, `gv003`, `gv007` (HĐ-B) | Chấm phiếu |
| Thư viện | `thuvien` | Tiếp nhận bản cuối |
| Sinh viên | `sv.6551019101` … `sv.6551019120` | Mỗi sinh viên một tài khoản |

Tài khoản đổi tên ngày 24/11/2026 (bỏ hậu tố cơ sở): `pdt` → `pdt`, `ldk.ct` → `ldk.ct`, `giaovu.ct` → `giaovu.ct`, `tbm.cau` → `tbm.cau`, `tbm.duong` → `tbm.duong`, `thuvien` → `thuvien`; MSSV `6551019101` → `6551019101`. Các tài khoản `.hcm` cũ, `pdt.2coso` và GV `gv009`, `gv010` không còn.

«Hội đồng & bảo vệ» (`/hoi-dong`): đăng nhập `gv003` (Chủ tịch HĐ-A đã chốt, Thư ký HĐ-B đang mở phiên) để xem phiếu đã nộp của SV 6551019111, nhập hộ và lập biên bản; `gv008` (Chủ tịch HĐ-B) để xác nhận chênh lệch; `giaovu.ct` / `ldk.ct` thấy khu «Quản lý Hội đồng theo đợt».

Mẹo trình diễn: đăng nhập `admin`, bấm **Ctrl+K** (hoặc nút «Đổi vai» trên thanh đầu trang), gõ tên tài khoản rồi Enter để đóng vai lần lượt các tài khoản trên mà không phải đăng xuất; đổi thẳng sang vai khác bằng «Đổi vai khác», «Quay về Quản trị» để trở lại. Tải lại trang vẫn giữ vai.

## Sinh viên và trạng thái đầu bộ demo

| Mã SV | Trạng thái | Lý do |
|---|---|---|
| 6551019101, 6551019102 | KHONG_DU_DK | Nợ 11 TC (T01) |
| 6551019103 | DA_GIAO | Đã có quyết định giao, chưa đến lượt chuyển sang đang thực hiện (job T04 chạy hằng ngày) |
| 6551019104 | DANG_THUC_HIEN | Có đơn xin dừng đang chờ xử lý |
| 6551019105 | DANG_THUC_HIEN | Có đơn xin gia hạn đang chờ xử lý |
| 6551019106 | YEU_CAU_CHINH_SUA | GVĐD yêu cầu sửa gấp (hạn 3 ngày) |
| 6551019107 | HOAN_BAO_VE | K6 không đạt: chưa học TTTN; hạn hoãn = hết học kỳ 2026.2 (D01) |
| 6551019108 | HOAN_BAO_VE | K5 không đạt: GPA dưới 1,90 |
| 6551019109 | PHAI_LAM_LAI | GVĐD không đồng ý (K3) |
| 6551019110 | DUOC_BAO_VE | Đủ điều kiện bảo vệ, chưa lập lịch |
| 6551019111 | DUOC_BAO_VE | Đã có lịch và phiếu chấm, hội đồng HĐ-B chưa chốt |
| 6551019112, 6551019113 | DAT | Hội đồng HĐ-A chốt, đạt |
| 6551019114 | PHAI_LAM_LAI | Hội đồng HĐ-A chốt, không đạt; tự động chuyển PHAI_LAM_LAI (T20) |
| 6551019115 | CHO_BAN_CUOI | Đã nộp bản cuối; chờ GVHD (gv001) xác nhận |
| 6551019116 | HOAN_TAT | Bản cuối đủ: GVHD xác nhận, Thư viện tiếp nhận |
| 6551019117 | DA_NOP_QUYEN | Nộp quyển, GVHD đồng ý, GVĐD chưa đọc; hồ sơ liêm chính (tỉ lệ trùng 40%) đang xử lý |
| 6551019118 | DAT | Hội đồng HĐ-A chốt, đạt |
| 6551019119 | DUOC_BAO_VE | Đủ điều kiện bảo vệ, chưa lập lịch |
| 6551019120 | CHO_XET | Thêm sau khi đã xét giao, chưa có kết quả xét |
| 6551019101 … 6551019120 khác | | Xem bảng trên |

Số lượng theo trạng thái (đo trên CSDL `Upm` tạo lại ngày 22/11/2026): KHONG_DU_DK 2, CHO_XET 1, DA_GIAO 1, DANG_THUC_HIEN 2, YEU_CAU_CHINH_SUA 1, HOAN_BAO_VE 2, PHAI_LAM_LAI 2, DUOC_BAO_VE 3, DAT 3, CHO_BAN_CUOI 1, HOAN_TAT 1, DA_NOP_QUYEN 1.

Hạn hoãn (HOAN_BAO_VE) lấy ngày kết thúc học kỳ từ bảng `LichHocKy` theo cơ sở (PĐT quản lý ở «Lịch học kỳ», `/lich-hoc-ky`); seed mẫu có ngày tạm 2024-2025 … 2028-2029 kể cả học kỳ hè (chờ BA, O10). Mở đợt bị chặn nếu thiếu học kỳ liền kề. Trước 22/11/2026 cấu hình này thiếu nên 6551019107/108 kẹt ở DA_NOP_QUYEN; nguyên nhân và cách sửa: `docs/PROGRESS.md` («Lỗi 6551019107/108 kẹt DA_NOP_QUYEN»).

Ghi chú về trạng thái DA_BAO_VE: trong luồng hiện tại, T17 chỉ chạy bên trong thao tác chốt điểm (và T18/T19 ngay sau đó), nên không có trạng thái DA_BAO_VE lưu lại. Hội đồng chưa chốt giữ hồ sơ ở DUOC_BAO_VE.

Dữ liệu kèm theo: quyết định giao (`DEMO-QD-GIAO-HCM-01`, đã ban hành, khóa dữ liệu), hai quyết định thành lập hội đồng đã ban hành, quyết định nháp `DEMO-NHAP-HCM-01`, lịch bảo vệ 7 suất cho hội đồng A và B, phiếu chấm và biên bản của các thành viên, báo cáo tiến độ ba mốc với nhận xét của GVHD, quyển PDF mẫu nhỏ (không phải tài liệu thật), và hai đơn từ chờ xử lý.

## Kịch bản trình diễn (10–15 phút)

Thứ tự gợi ý. Mỗi bước ghi rõ đăng nhập ai, bấm gì, thấy gì.

1. **Phòng Đào tạo (`pdt`, 3 phút).** Đăng nhập. Vào «Đợt ĐATN & xét điều kiện» → «Đợt demo HK1 2026–2027». Tab «Sinh viên & xét giao»: thấy 20 hồ sơ với đủ trạng thái trong bảng trên. Vào «Quyết định» (`/quan-ly-pdt/quyet-dinh`): lọc «Nháp» thấy `DEMO-NHAP-HCM-01`; mở chi tiết để xem trạng thái nháp và lý do chưa ban hành. Vào «Liêm chính» (`/quan-ly-pdt/liem-chinh`): thấy hồ sơ SV 6551019117 đang xử lý, mở chi tiết thấy ghi nhận và các phiên bản quyển kèm băm SHA-256.
2. **Phòng Đào tạo, chốt điểm (`pdt`, 2 phút).** Vào chi tiết đợt → «Chấm điểm» → chọn hội đồng A: thấy phiếu, biên bản; hội đồng đã chốt, kết quả đạt và không đạt. Chọn hội đồng B: chưa chốt, nút chốt còn hiện.
3. **Giáo vụ (`giaovu.ct`, 2 phút).** Đăng nhập. Vào «Đợt ĐATN & xét điều kiện» → `DEMO-HK1-26-27-HCM`: chi tiết đợt chỉ có lối vào «Hội đồng bảo vệ», «Xếp lịch bảo vệ», «Phòng bảo vệ» (quyền hẹp `LichBaoVe.QuanLy`, không có tab Sinh viên hay Quyết định). «Xếp lịch bảo vệ»: «SV chờ xếp (2)» là 6551019110 và 6551019119; đặt ô «Ngày» bằng ngày của lịch demo (bảy ngày sau ngày tạo CSDL; với CSDL tạo 22/11/2026 là 29/11/2026) để thấy 7 suất đã lưu của HĐ-A (ca 1–2) và HĐ-B (6551019111, ca 3). Có thể «Gợi ý xếp» cho HĐ-B rồi «Lưu lịch». Mở trực tiếp trang khác của đợt (ví dụ `/dot-datn/{id}/cham-diem`) sẽ về `/403`.
3b. **Lãnh đạo Khoa (`ldk.ct`, 2 phút).** Đăng nhập. Vào «Đợt ĐATN & xét điều kiện» → `DEMO-HK1-26-27-HCM`: chi tiết đợt chỉ có lối «Hội đồng bảo vệ» (quyền hẹp `HoiDong.DeXuat`; xếp lịch, phòng và các trang khác của đợt về `/403`). Trang Hội đồng: thấy HĐ-A, HĐ-B của khoa CT; «Đề xuất Hội đồng» → nhập mã, tên, khoa, ba thành viên (một Chủ tịch, một Thư ký) → «Lưu đề xuất»: HĐ mới ở «Đề xuất (chưa có QĐ)». Chọn «Chi tiết» → «Sửa đề xuất» đổi tên. Không có nút «Ghi nhận QĐ thành lập» (của PĐT).
4. **Giảng viên GVHD (`gv001`, 2 phút).** Đăng nhập. Vào «Quyển» (`/quyen`): thấy SV 6551019115 đã nộp bản cuối, chờ GVHD xác nhận. Xác nhận đồng ý → sang bước Thư viện.
5. **Thư viện (`thuvien`, 1 phút).** Vào «Thư viện» (`/thu-vien`): hàng đợi có 6551019115 với nút «Tiếp nhận» đã mở (sau bước 4). Bấm «Tiếp nhận»: hồ sơ rời hàng đợi, thành HOAN_TAT.
6. **Giảng viên GVĐD (`gv003`, 2 phút).** Đăng nhập. Vào «Quyển» (`/quyen`): SV 6551019117 đang chờ GVĐD đọc duyệt. Đọc duyệt đồng ý và nhập điểm GVĐD. Sau đó, PĐT chạy xét bảo vệ (`/dot-datn/{id}/xet-bao-ve`) để thấy 6551019117 chuyển sang DUOC_BAO_VE.
7. **Sinh viên (`sv.6551019104`, 2 phút).** Đăng nhập. Vào «Hồ sơ ĐATN của tôi» (`/ho-so`): thấy kết quả xét giao và «Xem dòng thời gian» của hồ sơ (chuyển trạng thái, đơn gửi, quyển đã nộp, theo thời điểm).
8. **Sinh viên đạt (`sv.6551019112`, 1 phút).** Đăng nhập. Hồ sơ ở DAT: nộp bản cuối (PDF) để chuyển sang CHO_BAN_CUOI, chờ GVHD và Thư viện như bước 4–5.

Chưa có trên giao diện: duyệt đơn tiến độ (xin dừng, gia hạn) của bộ môn. Đơn này xử lý qua API `POST /api/v1/tien-do/don/{id}/duyet`. Hộp đơn PĐT (`/quan-ly-pdt/hop-don`) chỉ hiện khung đơn tổng quát (ví dụ tạm dừng C03), không hiện đơn tiến độ của bộ demo.

## Phạm vi và giới hạn

- Đợt chỉ có tám đến mười hai trạng thái đầu của vòng đời. Kịch bản đầy đủ từng nhánh được kiểm trong `DemoDataSeederTests` (tích hợp, SQL Server thật).
- Đơn tạm dừng C03 (`DonTuTongQuat`) chưa có trong bộ demo; đơn đang có là đơn xin dừng và gia hạn qua khung đơn tiến độ (không hiện trong hộp đơn PĐT).
- Luồng làm lại có giao diện: SV ở PHAI_LAM_LAI hoặc KHONG_DU_DK bấm «Đăng ký làm lại» tại «Hồ sơ ĐATN của tôi» (`/ho-so`) khi có đợt mở cùng cơ sở; PĐT xem «Hồ sơ làm lại» của đợt tại `/dot-datn/{id}/lam-lai`. Đợt HK2 2026–2027 (`DEMO-HK2-26-27-HCM`) được tạo sẵn để thử. E2E `web/e2e/lam-lai.e2e.ts` kiểm luồng này.
- Bản cuối đã có giao diện: SV nộp ở «Quyển của tôi», GVHD xác nhận ở «Hướng dẫn & đọc duyệt», Thư viện tiếp nhận ở «Tiếp nhận bản cuối».
- E2E trình duyệt (`web/e2e/`, 18 test: luồng demo, làm lại, quyết định, Giáo vụ xếp lịch, Lãnh đạo Khoa đề xuất Hội đồng): `cd web && npm run e2e`. Mỗi lần chạy tự tạo CSDL demo mới tên duy nhất (`UpmE2E_…`), tự khởi động API trên đó và tự xóa CSDL khi xong, kể cả khi lỗi (`docs/TRIEN-KHAI.md` mục 9). Không đụng CSDL dev `Upm`.
- Kiểm một lần trên CSDL `Upm` (23/11/2026, script ngoài bộ E2E): đăng nhập được 61/61 tài khoản; 19 điểm kịch bản đều đúng: PĐT HN (đợt, QĐ nháp, liêm chính 6551019117, trang Lịch học kỳ có 2026-2027 và học kỳ hè), Giáo vụ HN (vào xếp lịch, SV chờ xếp 6551019110/6551019119, 7 suất ngày 29/11 gồm HĐ-B ca 3, không thấy tab Sinh viên), Lãnh đạo Khoa HN (chỉ lối Hội đồng, thấy HĐ-A, có nút Đề xuất Hội đồng), GVHD gv001, Thư viện HN, SV 6551019104 và 6551019107. Tổng 80/80 kiểm đạt.
- CSDL dev `Upm` đã được tạo lại ngày 22/11/2026 (người phụ trách cho phép xóa một lần) bằng migration + `Seed:Demo=true`; trạng thái đúng bảng trên.
- Ngưỡng 25% kiểm đạo văn cho khoa CT đại trà được bật trong bộ demo (ở dữ liệu seed mẫu đang tắt cho Kỹ thuật). Đây là thay đổi dữ liệu dev, chỉ áp dụng khi bật `Seed:Demo`.
- Quyển và bản cuối là tệp PDF mẫu rất nhỏ, không phải tài liệu thật.
- Tài khoản GV bổ sung (`gv005`, `gv007`, `gv008`) được bộ demo tạo thêm, không có trong seed mẫu.
