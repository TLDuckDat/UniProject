# Hướng dẫn sử dụng UPM (theo vai trò)

Tài liệu này mô tả các màn hình đã có (tính đến Phần 12). Phần chưa làm được đánh dấu **(chưa có)**. Đường dẫn là đường dẫn trên trình duyệt, sau khi đăng nhập.

## Chung

- Đăng nhập tại `/dang-nhap`. Phiên làm việc tự gia hạn; nếu hết phiên, hệ thống đưa về trang đăng nhập.
- Chọn cơ sở đang làm việc ở thanh trên (HN hoặc UTC2) nếu tài khoản thuộc nhiều cơ sở.
- Số điểm hiển thị một chữ số thập phân, dấu phẩy (ví dụ 7,5).

## Sinh viên

| Việc | Đường dẫn / cách làm |
|---|---|
| Xem lịch bảo vệ của mình | `/lich-cua-toi` (mục "Lịch bảo vệ của tôi") |
| Nộp minh chứng vắng có lý do | `/lich-cua-toi` → "Nộp minh chứng vắng": nhập lý do, đính kèm PDF/DOCX. Chỉ nộp khi vắng có lý do, trong hạn quy định |
| Đăng ký làm lại ĐATN ở đợt sau | API `POST /api/v1/svtrongdot/{id}/dang-ky-lam-lai` (chỉ khi hồ sơ đang PHAI_LAM_LAI hoặc KHONG_DU_DK và còn trong thời gian học tối đa). **(chưa có giao diện)** |
| Gửi đơn phúc khảo điểm | API `POST /api/v1/diem/{svTrongDotId}/phuc-khao` (sau khi có điểm đã chốt; mỗi lần chỉ một đơn đang chờ). **(chưa có giao diện; quy trình xử lý đơn chưa có)** |
| Nộp bản sửa sau bảo vệ, bản cuối | **(chưa có)** |

## Giảng viên (GVHD, GVĐD, thành viên Hội đồng)

| Việc | Đường dẫn / cách làm |
|---|---|
| Xem lịch các Hội đồng mình tham gia | `/lich-cua-toi` (mục "Lịch các Hội đồng tôi tham gia") |
| Chấm điểm bảo vệ (thành viên có mặt) | `/dot-datn/{id}/cham-diem` → chọn Hội đồng → "Phiếu của tôi": nhập điểm (0–10), nhận xét, **Lưu nháp** hoặc **Nộp phiếu**. Nộp rồi thì khóa. Nhận xét bắt buộc khi nộp. Bạn chỉ thấy phiếu của chính mình |
| Thư ký nhập điểm hộ | `/dot-datn/{id}/cham-diem` → "Nhập hộ (Thư ký)" cho thành viên có mặt chưa nộp (được đánh dấu nhập hộ) |
| Lập biên bản (Thư ký) | `/dot-datn/{id}/cham-diem` → "Biên bản" → nội dung → **Lưu biên bản**. Chênh lệch điểm được tính tự động |
| Xác nhận chênh lệch (Chủ tịch) | Khi chênh lệch từ 2,0 điểm trở lên: Chủ tịch bấm **Chủ tịch xác nhận** trong biên bản. Bắt buộc trước khi chốt |
| GVHD cho ý kiến, GVĐD đọc duyệt | Trên màn hình quyển và đọc duyệt (Phần 10, đã có) |

## Trưởng bộ môn / Lãnh đạo Khoa

- Duyệt đề tài và phân công GVHD trong phạm vi bộ môn/khoa (Phần 8, đã có).
- Xem lịch và Hội đồng trong phạm vi khoa: `/dot-datn/{id}`.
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
| Danh sách đủ điều kiện đẩy xét tốt nghiệp | API `GET /api/v1/dot-datn/{id}/xet-tot-nghiep` (GPA ≥ 2,00 và có bản cuối). **(chưa có giao diện)** |
| Xuất Excel kết quả | **(chưa có)** |

## Giáo vụ

- Xếp lịch bảo vệ và giờ các ca (`/dot-datn/{id}/xep-lich`), dời buổi đã lưu (nút "Dời") khi Hội đồng chưa mở phiên.
- Không mở phiên và không chốt điểm (thuộc PĐT, Chủ tịch, Thư ký theo phân quyền).

## Thư viện

- Tiếp nhận bản cuối và lưu trữ. **(chưa có: hàng đợi tiếp nhận)**

## Quản trị

- Danh mục (cơ sở, khoa, bộ môn, giảng viên, phòng bảo vệ, CTĐT, học phần), tài khoản và phân quyền, RuleSet và tham số (`/quan-tri/...`). Phòng bảo vệ quản lý tại `/quan-tri/phong-bao-ve`.
- Nhật ký hệ thống (AuditLog) chưa có màn hình xem. **(chưa có)**

## Ghi chú vận hành

- Sao lưu và triển khai: xem `docs/TRIEN-KHAI.md`.
- Các nợ kỹ thuật và vấn đề mở: xem `docs/PROGRESS.md` (mục "Vấn đề mở" và "Nợ kỹ thuật").
