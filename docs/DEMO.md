# Bộ dữ liệu demo (Đợt demo HK1 2026–2027)

Bộ dữ liệu này dành cho trình diễn và kiểm thử trên máy phát triển. Chỉ chạy ở môi trường **Development**, bật bằng cấu hình `Seed:Demo = true` (mặc định `false` trong `appsettings.Development.json`). Đặt biến môi trường `Seed__Demo=true` hoặc sửa tệp cấu hình rồi khởi động API. Bộ này cần dữ liệu mẫu (`Database:SeedSampleData = true`, mặc định ở Development).

Mật khẩu chung của mọi tài khoản demo: `Upm@123456` (chỉ môi trường phát triển).

## Chạy và làm lại

- Lần đầu: khởi động API có `Seed:Demo=true`. Bộ dữ liệu tạo một đợt ở mỗi cơ sở (HN, HCM), mỗi đợt 20 sinh viên.
- Chạy lại: nếu bộ đã đầy đủ thì bỏ qua (không nhân đôi). Nếu một lần chạy bị lỗi giữa chừng, API báo «đang dở dang»: tạo lại CSDL dev (`docker compose down -v`, `docker compose up -d`) rồi chạy lại.
- Bộ này ghi dữ liệu qua đúng service và workflow với tài khoản thật (kiểm quyền như khi đăng nhập). Dữ liệu nguồn (sinh viên, bảng điểm, danh mục) ghi thẳng như seed mẫu.

## Tài khoản theo vai trò

| Vai trò | Tài khoản | Cơ sở | Ghi chú |
|---|---|---|---|
| Quản trị | `admin` | toàn hệ thống | |
| Phòng Đào tạo | `pdt.hn`, `pdt.hcm` | HN, HCM | Ghi nhận QĐ, chốt điểm, liêm chính, mở phiên |
| Lãnh đạo Khoa CT | `ldk.ct.hn`, `ldk.ct.hcm` | HN, HCM | Đề xuất hội đồng |
| Giáo vụ | `giaovu.ct.hn`, `giaovu.ct.hcm` | HN, HCM | Xếp lịch bảo vệ |
| Trưởng bộ môn | `tbm.cau.hn`, `tbm.duong.hn`, `tbm.cau.hcm` | | Duyệt đề tài, phân công, xử lý đơn |
| Giảng viên GVHD | `gv001` (HN CAU), `gv002` (HN DUONG), `gv004` (HCM CAU) | | Ý kiến, nhận xét báo cáo, xác nhận bản cuối |
| Giảng viên GVĐD | `gv003` (HN), `gv005` (HCM) | | Đọc duyệt quyển |
| Thành viên hội đồng | `gv003`, `gv007`, `gv008` (HĐ-A HN); `gv008`, `gv003`, `gv007` (HĐ-B HN); `gv005`, `gv009`, `gv010` (HĐ-A HCM); `gv009`, `gv005`, `gv010` (HĐ-B HCM) | | Chấm phiếu |
| Thư viện | `thuvien.hn`, `thuvien.hcm` | HN, HCM | Tiếp nhận bản cuối |
| Sinh viên | `sv.65hn101` … `sv.65hn120`; `sv.65hcm101` … `sv.65hcm120` | HN, HCM | Mỗi sinh viên một tài khoản |

## Sinh viên và trạng thái đầu bộ demo (cơ sở HN; HCM tương tự với mã `65HCM1xx`)

| Mã SV | Trạng thái | Lý do |
|---|---|---|
| 65HN101, 65HN102 | KHONG_DU_DK | Nợ 11 TC (T01) |
| 65HN103 | DA_GIAO | Đã có quyết định giao, chưa đến lượt chuyển sang đang thực hiện (job T04 chạy hằng ngày) |
| 65HN104 | DANG_THUC_HIEN | Có đơn xin dừng đang chờ xử lý |
| 65HN105 | DANG_THUC_HIEN | Có đơn xin gia hạn đang chờ xử lý |
| 65HN106 | YEU_CAU_CHINH_SUA | GVĐD yêu cầu sửa gấp (hạn 3 ngày) |
| 65HN107 | DA_NOP_QUYEN (kịch bản là HOAN_BAO_VE, xem «Lệch đã biết») | K6 không đạt: chưa học TTTN |
| 65HN108 | DA_NOP_QUYEN (kịch bản là HOAN_BAO_VE, xem «Lệch đã biết») | K5 không đạt: GPA dưới 1,90 |
| 65HN109 | PHAI_LAM_LAI | GVĐD không đồng ý (K3) |
| 65HN110 | DUOC_BAO_VE | Đủ điều kiện bảo vệ, chưa lập lịch |
| 65HN111 | DUOC_BAO_VE | Đã có lịch và phiếu chấm, hội đồng HĐ-B chưa chốt |
| 65HN112, 65HN113 | DAT | Hội đồng HĐ-A chốt, đạt |
| 65HN114 | PHAI_LAM_LAI | Hội đồng HĐ-A chốt, không đạt; tự động chuyển PHAI_LAM_LAI (T20) |
| 65HN115 | CHO_BAN_CUOI | Đã nộp bản cuối; chờ GVHD (gv001) xác nhận |
| 65HN116 | HOAN_TAT | Bản cuối đủ: GVHD xác nhận, Thư viện tiếp nhận |
| 65HN117 | DA_NOP_QUYEN | Nộp quyển, GVHD đồng ý, GVĐD chưa đọc; hồ sơ liêm chính (tỉ lệ trùng 40%) đang xử lý |
| 65HN118 | DAT | Hội đồng HĐ-A chốt, đạt |
| 65HN119 | DUOC_BAO_VE | Đủ điều kiện bảo vệ, chưa lập lịch |
| 65HN120 | CHO_XET | Thêm sau khi đã xét giao, chưa có kết quả xét |
| 65HN101 … 65HN120 khác | | Xem bảng trên |

Số lượng theo trạng thái (mỗi cơ sở, đo trên CSDL mới ngày 22/11/2026): KHONG_DU_DK 2, CHO_XET 1, DA_GIAO 1, DANG_THUC_HIEN 2, YEU_CAU_CHINH_SUA 1, HOAN_BAO_VE 0, PHAI_LAM_LAI 2, DUOC_BAO_VE 3, DAT 3, CHO_BAN_CUOI 1, HOAN_TAT 1, DA_NOP_QUYEN 3 (65HN107, 65HN108, 65HN117).

**Lệch đã biết.** Trên CSDL mới, hai hồ sơ 65HN107 và 65HN108 (mỗi cơ sở) vẫn ở DA_NOP_QUYEN, chưa chuyển sang HOAN_BAO_VE như kịch bản. Lượt xét bảo vệ của đợt bỏ qua hai hồ sơ này; nguyên nhân chưa xác định (xem «Nợ kỹ thuật» trong `docs/PROGRESS.md`). Kiểm tích hợp `DemoDataSeederTests` vẫn kỳ vọng HOAN_BAO_VE 2 mỗi cơ sở và đang pass, nên khác biệt phát sinh ở CSDL chạy thật, không ở bộ kiểm.

Ghi chú về trạng thái DA_BAO_VE: trong luồng hiện tại, T17 chỉ chạy bên trong thao tác chốt điểm (và T18/T19 ngay sau đó), nên không có trạng thái DA_BAO_VE lưu lại. Hội đồng chưa chốt giữ hồ sơ ở DUOC_BAO_VE.

Dữ liệu kèm theo: quyết định giao (`DEMO-QD-GIAO-HN-01`, đã ban hành, khóa dữ liệu), hai quyết định thành lập hội đồng đã ban hành, quyết định nháp `DEMO-NHAP-HN-01` (và `…-HCM-01`), lịch bảo vệ 7 suất cho hội đồng A và B, phiếu chấm và biên bản của các thành viên, báo cáo tiến độ ba mốc với nhận xét của GVHD, quyển PDF mẫu nhỏ (không phải tài liệu thật), và hai đơn từ chờ xử lý.

## Kịch bản trình diễn (10–15 phút)

Thứ tự gợi ý. Mỗi bước ghi rõ đăng nhập ai, bấm gì, thấy gì.

1. **Phòng Đào tạo HN (`pdt.hn`, 3 phút).** Đăng nhập. Vào «Đợt ĐATN & xét điều kiện» → «Đợt demo HK1 2026–2027» (HN). Tab «Sinh viên & xét giao»: thấy 20 hồ sơ với đủ trạng thái trong bảng trên. Vào «Quyết định» (`/quan-ly-pdt/quyet-dinh`): lọc «Nháp» thấy `DEMO-NHAP-HN-01`; mở chi tiết để xem trạng thái nháp và lý do chưa ban hành. Vào «Liêm chính» (`/quan-ly-pdt/liem-chinh`): thấy hồ sơ SV 65HN117 đang xử lý, mở chi tiết thấy ghi nhận và các phiên bản quyển kèm băm SHA-256.
2. **Phòng Đào tạo, chốt điểm (`pdt.hn`, 2 phút).** Vào chi tiết đợt → «Chấm điểm» → chọn hội đồng A: thấy phiếu, biên bản; hội đồng đã chốt, kết quả đạt và không đạt. Chọn hội đồng B: chưa chốt, nút chốt còn hiện.
3. **Giáo vụ (`giaovu.ct.hn`, 1 phút).** Chưa đi được từ giao diện: `giaovu.ct.hn` đăng nhập được nhưng mở `/dot-datn` hoặc `/dot-datn/{id}/xep-lich` đều bị chuyển tới `/403`, vì module Đợt ĐATN chỉ cho quyền `DotQuanLy` hoặc `XetDieuKienChay` (`app.routes.ts`). Giáo vụ có quyền `LichBaoVeXep` nhưng chưa có lối vào giao diện xếp lịch. Dữ liệu 7 suất đã lưu, hai hội đồng và ba ca vẫn có trong CSDL. Cần quyết định phân quyền (xem `docs/PHAN-QUYEN.md`).
4. **Giảng viên GVHD (`gv001`, 2 phút).** Đăng nhập. Vào «Quyển» (`/quyen`): thấy SV 65HN115 đã nộp bản cuối, chờ GVHD xác nhận. Xác nhận đồng ý → sang bước Thư viện.
5. **Thư viện (`thuvien.hn`, 1 phút).** Vào «Thư viện» (`/thu-vien`): hàng đợi có 65HN115 với nút «Tiếp nhận» đã mở (sau bước 4). Bấm «Tiếp nhận»: hồ sơ rời hàng đợi, thành HOAN_TAT.
6. **Giảng viên GVĐD (`gv003`, 2 phút).** Đăng nhập. Vào «Quyển» (`/quyen`): SV 65HN117 đang chờ GVĐD đọc duyệt. Đọc duyệt đồng ý và nhập điểm GVĐD. Sau đó, PĐT chạy xét bảo vệ (`/dot-datn/{id}/xet-bao-ve`) để thấy 65HN117 chuyển sang DUOC_BAO_VE.
7. **Sinh viên (`sv.65hn104`, 2 phút).** Đăng nhập. Vào «Hồ sơ ĐATN của tôi» (`/ho-so`): thấy kết quả xét giao và «Xem dòng thời gian» của hồ sơ (chuyển trạng thái, đơn gửi, quyển đã nộp, theo thời điểm).
8. **Sinh viên đạt (`sv.65hn112`, 1 phút).** Đăng nhập. Hồ sơ ở DAT: nộp bản cuối (PDF) để chuyển sang CHO_BAN_CUOI, chờ GVHD và Thư viện như bước 4–5.

Chưa có trên giao diện: duyệt đơn tiến độ (xin dừng, gia hạn) của bộ môn. Đơn này xử lý qua API `POST /api/v1/tien-do/don/{id}/duyet`. Hộp đơn PĐT (`/quan-ly-pdt/hop-don`) chỉ hiện khung đơn tổng quát (ví dụ tạm dừng C03), không hiện đơn tiến độ của bộ demo.

## Phạm vi và giới hạn

- Đợt chỉ có tám đến mười hai trạng thái đầu của vòng đời. Kịch bản đầy đủ từng nhánh được kiểm trong `DemoDataSeederTests` (tích hợp, SQL Server thật).
- Đơn tạm dừng C03 (`DonTuTongQuat`) chưa có trong bộ demo; đơn đang có là đơn xin dừng và gia hạn qua khung đơn tiến độ (không hiện trong hộp đơn PĐT).
- Luồng làm lại có giao diện: SV ở PHAI_LAM_LAI hoặc KHONG_DU_DK bấm «Đăng ký làm lại» tại «Hồ sơ ĐATN của tôi» (`/ho-so`) khi có đợt mở cùng cơ sở; PĐT xem «Hồ sơ làm lại» của đợt tại `/dot-datn/{id}/lam-lai`. Đợt HK2 2026–2027 (`DEMO-HK2-26-27-{CƠ SỞ}`) được tạo sẵn để thử. E2E `web/e2e/lam-lai.e2e.ts` kiểm luồng này.
- Bản cuối đã có giao diện: SV nộp ở «Quyển của tôi», GVHD xác nhận ở «Hướng dẫn & đọc duyệt», Thư viện tiếp nhận ở «Tiếp nhận bản cuối».
- E2E trình duyệt (`web/e2e/`, 14 test: luồng demo, làm lại, quyết định) chạy trên CSDL demo mới: đặt `ConnectionStrings__Upm` trỏ tới một CSDL riêng (tạo mới trên cùng server, không xóa CSDL nào), `Seed__Demo=true`, rồi `npm run e2e`. Các test «ghi» đổi trạng thái hồ sơ demo nên chỉ chạy đúng một lần trên CSDL mới; test «chỉ đọc» chạy lại được.
- Kiểm một lần ngày 22/11/2026 (không thuộc bộ E2E): đăng nhập được 61/61 tài khoản trong bảng trên; các điểm kịch bản của PĐT HN, GVHD gv001, Thư viện HN và SV 65HN104/65HN107 đều hiện đúng. Lệch: xem «Lệch đã biết» và Giáo vụ ở bước 3.
- CSDL dev `Upm` (đã seed trước đây) thiếu vài tài khoản mẫu (gv002, tbm.duong.hn, sv.65hn004/005) và có đợt demo dở dang: không chạy được `Seed:Demo` trên đó. Cần tạo lại CSDL dev (`docker compose down -v`, `docker compose up -d`) — quyết định của người phụ trách vì xóa dữ liệu.
- Ngưỡng 25% kiểm đạo văn cho khoa CT đại trà được bật trong bộ demo (ở dữ liệu seed mẫu đang tắt cho Kỹ thuật). Đây là thay đổi dữ liệu dev, chỉ áp dụng khi bật `Seed:Demo`.
- Quyển và bản cuối là tệp PDF mẫu rất nhỏ, không phải tài liệu thật.
- Tài khoản GV bổ sung (`gv005`, `gv007`–`gv010`), Lãnh đạo Khoa và Giáo vụ HCM, Thư viện HCM được bộ demo tạo thêm, không có trong seed mẫu.
