# Báo cáo sáng – chạy tự động (bản tạm, cập nhật lần cuối khi kết thúc)

Chi tiết từng mục và quyết định: `docs/PROGRESS.md` (mục "KẾ HOẠCH CHẠY TỰ ĐỘNG", "Quyết định tạm – cần BA xác nhận", "Vấn đề mở").

## Đã xong (kèm mã commit)

- **Phần 11 – 11.6b hoàn tất**: A1 `fe2ab35`, A2 vitest `92b29f6` (xem vấn đề mở bên dưới), A3 giờ các ca `9307156` (+ format `2c2a8fd`), A4 dời lịch `63b9a22`, A5 dropdown GV tìm kiếm server `b4ccbff`, B6/B7/B9 phiên bảo vệ `b0b0355`, B8/B10 lịch của tôi `4bf2d09`.
- **Phần 12.1 (API + test)**: phiếu điểm thành viên có mặt, nộp khóa, E09 nhận xét, Thư ký nhập hộ E11 — `61cd3ae`. Giao diện nhập phiếu để 12.8.
- Kế hoạch đã chép vào PROGRESS (`d5f96ae`).

## Đang dở / chưa làm

- **12.2 – 12.8** (E07 tạo DiemDATN 0, tính điểm và chênh lệch, biên bản, chốt, sửa sau chốt, test, giao diện) chưa làm.
- **Phần 13, 14, 15** chưa làm.
- Test FE mới cho các màn hình 11.6b (dời lịch, phiên bảo vệ, lịch của tôi, dropdown GV) **chưa có** — xem vấn đề mở.

## Test hiện tại

- `dotnet test Upm.sln`: Domain 377/377, Integration 181/181 — xanh (lần chạy gần nhất sau 12.1).
- `npm run build`, `lint`, `format:check`: exit 0. `npm test`: 86/86 — xanh (không thêm spec mới vì lỗi runner Vitest, xem dưới).

## Vấn đề mở

1. **Vitest "failed to find the runner"**: thêm bất kỳ spec mới nào import `XepLichPage` (kể cả bản sao nguyên văn của spec hiện có) làm toàn bộ 23 file spec báo lỗi, deterministic; spec trống thì không. Lần đầu sau `npm ci` cũng lỗi một lần rồi tự hết. `vitest@4.0.8` (thử tạm, không lưu) bị treo ngay khi RUN. Đã thử: xóa `.angular`, bỏ test mới giữ khai báo, đổi tên biến, tsc (không lỗi). Chưa xác định nguyên nhân. Hướng: đọc thứ tự `setupFiles`/`collectTests` trong `@vitest/runner` 4.1.12; thử `runner-config` của Angular builder; tách bundle. Hệ quả: test FE cho màn hình mới chưa được viết. Logic nghiệp vụ đã có test tích hợp backend.
2. Cảnh báo CA1725/CA1822/CA1861 có sẵn trong `HoiDongService`, `LichBaoVeService`, `MoPhienService`, `PhongBaoVeService` (không do phiên này gây ra; chưa sửa).
3. Danh sách SV chờ xếp lịch (xep-lich) vẫn lấy một trang 500 (đó là danh sách, không phải dropdown).
4. PDF lịch chưa in giờ ca; lưu lịch chưa kiểm ca đã cấu hình giờ.

## Quyết định tạm – cần BA xác nhận

- E09: nhận xét bắt buộc khi NỘP phiếu (đặc tả E09 là "HĐ đánh trượt khi SV không giải trình số liệu").
- Quyền nhập phiếu theo tư cách thành viên Hội đồng có mặt; chưa có mã quyền riêng trong ma trận.
- Thư ký nhập hộ chỉ cho thành viên có mặt chưa nộp; phiếu được đánh dấu NhapHo và nộp luôn.
- Giờ các ca cấu hình theo đợt (bảng CaBaoVe).
- Dời lịch giữ nguyên Hội đồng; chỉ dời buổi DuKien khi HĐ chưa mở phiên.
- Minh chứng vắng: tệp do SV nộp (chỉ SV chính chủ); Giáo vụ/PĐT tải lên khi ghi vắng E06.

## Việc bạn cần làm khi thức dậy

1. Xem "Vấn đề mở" số 1: quyết định hướng sửa Vitest (hoặc chấp nhận để test FE cho các màn hình mới ở trạng thái nợ).
2. Trả lời các điểm "Quyết định tạm – cần BA xác nhận" (đặc biệt E09 và quyền nhập phiếu).
3. Kiểm tra giao diện các màn hình mới trên trình duyệt (chưa có test FE): Lịch của tôi, Phiên bảo vệ, Dời buổi, dropdown GV.
