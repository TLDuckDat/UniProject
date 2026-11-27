# Hướng dẫn sử dụng UPM (theo vai trò)

Tài liệu này mô tả các màn hình đã có (cập nhật 2026-11-18, đến Phần 15). Phần chưa làm được đánh dấu **(chưa có)**. Đường dẫn là đường dẫn trên trình duyệt, sau khi đăng nhập.

## Chung

- Đăng nhập tại `/dang-nhap`. Phiên làm việc tự gia hạn; nếu hết phiên, hệ thống đưa về trang đăng nhập.
- Hệ thống chỉ có một cơ sở (Phân hiệu TP.HCM – UTC2); không cần chọn cơ sở.
- Số điểm hiển thị một chữ số thập phân, dấu phẩy (ví dụ 7,5).
- Tệp tải lên có giới hạn dung lượng: quyển ĐATN tối đa 100 MB; tệp khác (minh chứng, báo cáo tiến độ, quyết định, file import) tối đa 20 MB. Giao diện kiểm dung lượng ngay khi chọn tệp và báo rõ giới hạn; tệp quá lớn không được gửi. Hai ngưỡng này là quyết định tạm, chờ Khoa xác nhận.

## Sinh viên

| Việc | Đường dẫn / cách làm |
|---|---|
| Xem lịch bảo vệ của mình | `/lich-cua-toi` (mục "Lịch bảo vệ của tôi") |
| Xem kết quả xét giao, khiếu nại và dòng thời gian hồ sơ | `/ho-so`: mỗi hồ sơ có **Xem dòng thời gian** (chuyển trạng thái, đơn gửi và kết quả xử lý, nộp quyển, theo thời điểm). Gửi khiếu nại kết quả xét giao ở đây khi còn được phép |
| Nộp quyển (bản chính PDF, tối đa 100 MB) | `/quyen` → tab "Quyển của tôi" → chọn PDF → **Nộp**. Giao diện chỉ nhận PDF. Chỉ nộp trong hạn nộp quyển |
| Nộp minh chứng vắng có lý do | `/lich-cua-toi` → "Nộp minh chứng vắng": nhập lý do, đính kèm PDF/DOCX. Chỉ nộp khi vắng có lý do, trong hạn quy định |
| Đăng ký làm lại ĐATN ở đợt sau | API `POST /api/v1/svtrongdot/{id}/dang-ky-lam-lai` (chỉ khi hồ sơ đang PHAI_LAM_LAI hoặc KHONG_DU_DK và còn trong thời gian học tối đa). **(chưa có giao diện)** |
| Gửi đơn phúc khảo điểm | API `POST /api/v1/diem/{svTrongDotId}/phuc-khao` (sau khi có điểm đã chốt; mỗi lần chỉ một đơn đang chờ). **(chưa có giao diện; quy trình xử lý đơn chưa có)** |
| Nộp bản cuối (PDF) sau bảo vệ | `/quyen` → tab «Quyển của tôi» → mục «Bản cuối (sau bảo vệ)» khi hồ sơ đạt (DAT) hoặc đang chờ bản cuối. Trong hạn `SoNgayNopBanCuoi` (mặc định 14 ngày lịch sau buổi bảo vệ). Nộp lại được khi GVHD yêu cầu. Sau đó GVHD xác nhận, Thư viện tiếp nhận |
| Gửi đơn tạm dừng (C03) khi nghỉ học tạm thời | API `POST /api/v1/svtrongdot/{id}/don-tu` với loại `TamDung` và nội dung. Phòng ĐT duyệt trong 7 ngày; đồng ý thì hồ sơ chuyển tạm dừng. **(chưa có giao diện)** |

## Giảng viên (GVHD, GVĐD, thành viên Hội đồng)

| Việc | Đường dẫn / cách làm |
|---|---|
| Xem lịch các Hội đồng mình tham gia | `/lich-cua-toi` (mục "Lịch các Hội đồng tôi tham gia") |
| Xem các Hội đồng mình tham gia | Menu **«Hội đồng & bảo vệ»** (`/hoi-dong`): mỗi Hội đồng một thẻ – trạng thái (Nháp → Đã có QĐ → Đang mở phiên → Đã chốt điểm) kèm gợi ý bước tiếp theo, chức danh của bạn, thành viên, các buổi bảo vệ, số phiếu đã nộp và phiếu của bạn |
| Chấm điểm bảo vệ (thành viên có mặt) | `/hoi-dong` → dòng sinh viên → **Chấm phiếu** (chỉ khi Hội đồng đang mở phiên và bạn có mặt): nhập điểm (0–10), nhận xét, **Lưu nháp** hoặc **Nộp phiếu**. Nộp rồi thì khóa (nút đổi thành «Xem phiếu»). Nhận xét bắt buộc khi nộp. Bạn chỉ thấy phiếu của chính mình |
| Thư ký nhập điểm hộ | `/hoi-dong` → **Nhập hộ** (chỉ Thư ký) cho thành viên có mặt chưa nộp (được đánh dấu nhập hộ) |
| Lập biên bản (Thư ký) | `/hoi-dong` → **Biên bản** → nội dung → **Lưu biên bản (Thư ký)**. Chênh lệch điểm được tính tự động; **Tải PDF** khi đã lập. Thành viên khác chỉ xem nội dung |
| Xác nhận chênh lệch (Chủ tịch) | Khi chênh lệch từ 2,0 điểm trở lên: Chủ tịch mở **Biên bản** ở `/hoi-dong` và bấm **Chủ tịch xác nhận**. Bắt buộc trước khi chốt |
| GVHD cho ý kiến, GVĐD đọc duyệt | Trên màn hình quyển và đọc duyệt (Phần 10, đã có) |
| GVHD xác nhận bản cuối | `/quyen` → «Hướng dẫn & đọc duyệt» → «Bản cuối chờ xác nhận (GVHD)»: **Đồng ý**, hoặc **Yêu cầu nộp lại** (bắt buộc nhận xét). Chỉ hiện hồ sơ mà GV là GVHD |

## Trưởng bộ môn / Lãnh đạo Khoa

- Duyệt đề tài và phân công GVHD trong phạm vi bộ môn/khoa (Phần 8, đã có).
- Xem lịch và Hội đồng trong phạm vi khoa: `/dot-datn/{id}`, hoặc menu **«Hội đồng & bảo vệ»** (`/hoi-dong`) → «Quản lý Hội đồng theo đợt» → **Hội đồng** của đợt (Lãnh đạo Khoa đề xuất, sửa Hội đồng nháp).
- Số liệu tổng hợp theo đợt: API `GET /api/v1/dot-datn/{id}/thong-ke` (phạm vi theo quyền). **(giao diện dashboard chưa có)**

## Phòng Đào tạo (PĐT)

| Việc | Đường dẫn / cách làm |
|---|---|
| Quản lý đợt | `/dot-datn` và chi tiết `/dot-datn/{id}` |
| Xét điều kiện giao / bảo vệ | `/dot-datn/{id}/xet-bao-ve` (Phần 11, đã có) |
| Hội đồng và quyết định thành lập | `/dot-datn/{id}/hoi-dong` |
| Xếp lịch bảo vệ | `/dot-datn/{id}/xep-lich` (có "Giờ các ca") |
| Phiên bảo vệ: mở phiên, ghi vắng, duyệt minh chứng | `/dot-datn/{id}/phien-bao-ve` |
| Chấm điểm: xem phiếu, biên bản, **chốt điểm Hội đồng** | `/dot-datn/{id}/cham-diem` → chọn Hội đồng → **Chốt điểm Hội đồng**. Nếu bị chặn, thông báo nêu rõ lý do (thiếu phiếu, chênh lệch chưa xác nhận, thiếu điểm quá trình) |
| Sửa điểm sau chốt (F06) | `/dot-datn/{id}/cham-diem` → "Sửa điểm (PĐT)" → bắt buộc số quyết định và lý do. Không đổi được kết quả đạt/không đạt |
| Xét tốt nghiệp và đẩy xét | `/dot-datn/{id}/xet-tot-nghiep`: danh sách SV đạt ĐATN với điều kiện G01/G02, xếp loại theo GPA, **cảnh báo G03** (thiếu chứng chỉ, chỉ cảnh báo) và **gợi ý G05** (hạ hạng, chỉ gợi ý). Nút **Đẩy xét (xuất Excel)** tải danh sách và **ghi một lượt đẩy** (thời điểm, người đẩy, danh sách SV). SV đã đẩy được đánh dấu; đẩy lại SV đã đẩy phải xác nhận. **Đẩy xét không đổi trạng thái hồ sơ** (quyết định tạm, chờ BA xác nhận) |
| Xuất Excel bảng điểm đợt | `/dot-datn/{id}/cham-diem` → **Xuất bảng điểm đợt (Excel)** (theo phạm vi cơ sở) |
| Báo cáo Excel: xét giao, phân công, lịch bảo vệ, hoãn/làm lại | Trên chi tiết đợt `/dot-datn/{id}`: bốn nút **… (Excel)** (Kết quả xét giao, Phân công, Lịch bảo vệ, Hoãn / làm lại). Theo phạm vi cơ sở |
| Hộp đơn chờ xử lý (tạm dừng C03) | `/quan-ly-pdt/hop-don`: **Đồng ý** hoặc **Từ chối** (từ chối bắt buộc lý do) |
| Hồ sơ liêm chính (D11, G06) | `/quan-ly-pdt/liem-chinh`: hồ sơ mở tự động khi tỉ lệ đạo văn vượt ngưỡng. Ghi nhận, kết luận một lần (vi phạm hoặc không). Chi tiết hiện các phiên bản quyển kèm băm SHA-256 |
| Quyết định (quản lý tập trung) | `/quan-ly-pdt/quyet-dinh`: lọc theo loại và trạng thái (Nháp / Ban hành). **Tạo quyết định nháp** ở cơ sở đang làm việc, rồi mở chi tiết `/quan-ly-pdt/quyet-dinh/{id}` để: sửa nháp (số, ngày, loại, người ký, ghi chú); **gắn bản scan** (PDF/DOCX, tối đa 20 MB); thêm hoặc bỏ **đối tượng** khi còn nháp (sinh viên trong đợt, hội đồng); **Ban hành** (cần số và scan đã lưu; hộp xác nhận cảnh báo khóa dữ liệu liên quan). Quyết định đã ban hành chỉ đổi bằng **quyết định điều chỉnh** (nút «Tạo quyết định điều chỉnh» trên chi tiết). Đối tượng hiện theo mã (SV theo MSSV; hội đồng theo số hiệu, chưa có tên) |

## Giáo vụ

- Xếp lịch bảo vệ và giờ các ca (`/dot-datn/{id}/xep-lich`), dời buổi đã lưu (nút "Dời") khi Hội đồng chưa mở phiên. Lối tắt: menu **«Hội đồng & bảo vệ»** (`/hoi-dong`) → «Quản lý Hội đồng theo đợt» → **Hội đồng** / **Xếp lịch** / **Phiên bảo vệ** của từng đợt.
- Không mở phiên và không chốt điểm (thuộc PĐT, Chủ tịch, Thư ký theo phân quyền).

## Thư viện

- Hàng đợi tiếp nhận bản cuối: `/thu-vien`. Chỉ hiện bản cuối của cơ sở mình và chưa lưu trữ. Nút **Tiếp nhận** khóa khi GVHD chưa đồng ý cho bản cuối; tiếp nhận xong, bản cuối rời khỏi hàng đợi.

## Quản trị

- Danh mục (cơ sở, khoa, bộ môn, giảng viên, phòng bảo vệ, CTĐT, học phần), tài khoản và phân quyền, RuleSet và tham số (`/quan-tri/...`). Phòng bảo vệ quản lý tại `/quan-tri/phong-bao-ve`.
- **Chuyển vai trò để kiểm thử** (`/quan-tri/chuyen-vai-tro`, chỉ khi bật `QuanTri:ChoPhepChuyenVaiTro` – mặc định tắt ở production): chọn vai trò, tìm tài khoản, bấm «Đóng vai». Nhanh hơn: ở bất kỳ trang nào bấm nút **«Đổi vai»** trên thanh đầu trang hoặc **Ctrl+K**, gõ tên tài khoản, Enter – trang đang xem giữ nguyên nếu vai mới được vào. Giao diện chạy đúng quyền của tài khoản đó, dải cam ở đầu trang nhắc đang đóng vai, có «Đổi vai khác» (đổi thẳng, không cần quay về) và «Quay về Quản trị». Tải lại trang vẫn giữ vai; đóng tab là hết. Mọi lần bắt đầu/kết thúc được ghi nhật ký.
- Nhật ký hệ thống (AuditLog) chưa có màn hình xem. **(chưa có)**
- Giới hạn dung lượng tải tệp (`Files:GioiHanToiDaMB`, quyển, tệp khác) là cấu hình triển khai: đổi phải làm lại triển khai, xem `docs/TRIEN-KHAI.md` mục 8.

## Ghi chú vận hành

- Sao lưu và triển khai: xem `docs/TRIEN-KHAI.md`. Kiểm thử trình duyệt: mục 9. Đo hiệu năng: mục 10.
- Các nợ kỹ thuật và vấn đề mở: xem `docs/PROGRESS.md` (mục "Vấn đề mở" và "Nợ kỹ thuật").
