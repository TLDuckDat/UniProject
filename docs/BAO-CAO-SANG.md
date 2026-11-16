# Báo cáo sáng – chạy tự động không giám sát

Cửa sổ làm việc: khoảng 00:00 → 03:00 (ngày 17/11). Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` (mục "KẾ HOẠCH CHẠY TỰ ĐỘNG", "Quyết định tạm – cần BA xác nhận", "Vấn đề mở").

## 1. Trạng thái tổng

| Phần | Trạng thái | Ghi chú |
|---|---|---|
| Phần 11 (kể cả 11.6b) | **Xong** | A1–A5, B6–B10 đều có commit (xem mục 2) |
| Phần 12 | Một phần | 12.1–12.7 xong (backend + test; 12.7 gồm T15 trực tuyến và quy tắc vắng mặt qua API). 12.8 một phần (giao diện chưa có liên kết, chưa có PDF biên bản, Excel, test FE) |
| Phần 13 | Một phần nhỏ | 13.3 xong (backend). 13.2 một phần. 13.1, 13.4–13.8 chưa làm |
| Phần 14 | Một phần | 14.1 và 14.4 xong (backend). 14.2 (dashboard ngx-echarts) và 14.3 (Excel) chưa làm vì cần thư viện mới và kiểm license |
| Phần 15 | Một phần | 15.2 (rà soát xong 22 endpoint, vá 2 lỗ hổng phạm vi; còn IDOR mở rộng, header bảo mật, bộ đếm đăng nhập), 15.4 (Docker, đã build và smoke test), 15.5 (hướng dẫn theo vai trò). 15.1 (Playwright) và 15.3 (hiệu năng) chưa làm |

## 2. Đã xong (kèm mã commit)

- Phần 11: A1 `fe2ab35`; A2 vitest `92b29f6`; A3 giờ các ca `9307156` (+ format `2c2a8fd`); A4 dời lịch `63b9a22`; A5 dropdown GV tìm kiếm phía server `b4ccbff`; B6/B7/B9 phiên bảo vệ `b0b0355`; B8/B10 lịch của tôi `4bf2d09`.
- Kế hoạch và ghi chú: chép kế hoạch vào PROGRESS `d5f96ae`; ghi vấn đề Vitest `b9d1c7f`, `7ee337c`.
- 12.1 phiếu điểm (nhập, nộp khóa, E09 nhận xét, Thư ký nhập hộ E11) `61cd3ae`.
- 12.2 E07 tạo DiemDATN điểm 0 và tạo bù `4af2b1e`.
- 12.4 biên bản, 12.5 chốt điểm, 12.6 sửa điểm F06 và phúc khảo F05 `e188e0b`.
- 12.8 (một phần) trang chấm điểm `117a43d`.
- 13.2 (một phần) danh sách đủ điều kiện xét tốt nghiệp, 13.3 làm lại `52bebaf`.
- 14.1 thống kê bằng SQL, 14.4 kiểm khớp `64f7709`.
- 15.4 Dockerfile API và web, nginx, compose mẫu, tài liệu triển khai `e681953`.
- 15.2 kiểm phân quyền endpoint, 15.5 hướng dẫn sử dụng `3548d58`.
- 12.7 quy tắc chốt qua API (T15 trực tuyến, thành viên vắng mặt không cần nộp phiếu) `2570878`.
- 15.2 rà soát 22 endpoint "chỉ cần đăng nhập" và vá 2 lỗ hổng phạm vi (đạo văn/bản bảo vệ ngoài cơ sở; BM duyệt đơn tiến độ ngoài cơ sở) `368f78f`.

## 3. Test hiện tại

- `dotnet build Upm.sln`: exit 0.
- `dotnet test Upm.sln`: **Domain 377/377**, **Integration 199/199**, exit 0 (lần chạy đầy đủ gần nhất, sau commit `368f78f`).
- Web: `npm run build`, `npm run lint`, `npm run format:check`: exit 0. `npm test`: **86/86** (không thêm spec mới vì lỗi runner Vitest, xem mục 4).
- Docker: `upm-api:verify` và `upm-web:verify` build thành công (image cục bộ, có thể xóa).

## 4. Vấn đề mở (cần bạn xem)

1. **Vitest "failed to find the runner"** (chặn việc viết test FE cho các màn hình mới). Bằng chứng: thêm `[routerLink]` tới route mới (`cham-diem`) vào `chi-tiet-dot.page.ts` hoặc `xep-lich.page.ts` làm lỗi tái lập 2/2 lần; gỡ liên kết thì 86/86. Thêm spec mới import `XepLichPage` (kể cả bản sao nguyên văn) cũng làm đỏ toàn bộ. Đã thử và loại trừ: xóa `.angular`, `isolate: false`, vitest 4.0.8 (treo), bỏ test mới giữ khai báo. Chưa xác định nguyên nhân gốc (nghi thứ tự nạp chunk của esbuild với bundle test). Vì vậy: **các màn hình mới chưa có test FE**, và **chưa có liên kết** tới trang chấm điểm (mở được bằng URL `/dot-datn/{id}/cham-diem`).
2. ~~**Bảo mật – 22 endpoint chỉ kiểm đăng nhập**~~ **Đã rà soát (15.2).** 19 endpoint có kiểm phạm vi/vai trò trong service (chứng cứ ghi trong `EndpointPhanQuyenTests`). 3 endpoint đạo văn/bản bảo vệ chỉ kiểm vai trò → đã thêm kiểm cơ sở. Duyệt đơn tiến độ của BM không kiểm phạm vi → đã thêm kiểm cơ sở. Danh sách `NoChoRaSoat` đã bỏ. Còn nợ: test cho nhánh BM duyệt đơn ngoài cơ sở (seed không có BM ở HCM).
3. Cảnh báo CA1725/CA1822/CA1861 có sẵn trong `HoiDongService`, `LichBaoVeService`, `MoPhienService`, `PhongBaoVeService` (không do phiên này gây ra; chưa sửa).
4. Điểm quá trình khi chốt: GVHD lấy từ `YKienGVHD.DiemGVHD`, GVĐD lấy từ `KetQuaDocDuyet.DiemGVDD`. Thiếu một trong hai thì không cho chốt.

## 5. Quyết định tạm – cần BA xác nhận

- **E09**: nhận xét bắt buộc khi NỘP phiếu (đặc tả E09 là HĐ đánh trượt khi SV không giải trình được số liệu).
- **Quyền nhập phiếu**: theo tư cách thành viên Hội đồng có mặt. Chưa có mã quyền riêng trong ma trận `docs/PHAN-QUYEN.md`.
- **Thư ký nhập hộ**: chỉ cho thành viên có mặt chưa nộp; phiếu được đánh dấu nhập hộ và nộp luôn.
- **Điểm quá trình của SV vắng không lý do** (E07): ghi 0. Kết quả KHÔNG ĐẠT vẫn đúng vì điểm quá trình tối đa < 5,5 khi điểm bảo vệ = 0.
- **Sửa điểm sau chốt (F06)**: không được làm đổi đạt/không đạt; trường hợp đó bị chặn (chưa có quy trình).
- **Phúc khảo (F05)**: chỉ tạo đơn chờ xử lý; quy trình xử lý đơn chưa có.
- **G04 (thời gian học tối đa)**: thiếu thông tin tiến độ của SV thì CHẶN làm lại (không đoán).
- **GPA đẩy xét tốt nghiệp (G02)**: ưu tiên GPA chính thức (ThongTinTienDoSV), không có thì dùng GPA tích lũy của bản chụp xét gần nhất.
- **Giờ các ca** cấu hình theo đợt (bảng `CaBaoVe`), không theo cơ sở hay phòng.
- **Dời lịch** giữ nguyên Hội đồng; chỉ dời buổi DuKien khi HĐ chưa mở phiên.
- **Phạm vi của Trưởng BM là cơ sở, không phải khoa của SV** (15.2): BM xử lý đạo văn, bản bảo vệ và đơn tiến độ trong cơ sở được phép. Thử lọc theo khoa làm đỏ 4 test hiện có (seed đặt BM khoa CT xử lý SV khoa KT). Cần BA xác nhận; nếu phải lọc theo khoa/bộ môn thì sửa seed và các test.
- **Danh mục đề tài đã duyệt cho SV** (15.2): SV xem đề tài đã duyệt của đợt bất kỳ. Giữ nguyên; cần BA xác nhận giới hạn theo cơ sở/đợt.

## 6. Nợ chưa làm (theo thứ tự ưu tiên đề xuất)

- 12.8 (PDF biên bản, bố cục máy tính bảng, liên kết giao diện sau khi xử lý vấn đề 1).
- F07 trừ điểm vi phạm (cột `TruDiemViPhamPct` có sẵn, chưa có API nhập và chưa áp dụng vào chốt).
- Xuất Excel (12.6, 14.3): cần chọn thư viện và kiểm license (`scripts/check-licenses.cmd`).
- Dashboard (14.2): cần ngx-echarts (gói mới, kiểm license).
- Phần 13: 13.1 bản cuối (chưa có thiết kế dữ liệu GVHD xác nhận), 13.4 khung đơn từ tổng quát, 13.5, 13.6 hồ sơ liêm chính, 13.7 test G01–G05, 13.8 giao diện.
- Phần 15: 15.1 Playwright E2E (gói mới), 15.2 còn IDOR mở rộng trên PhienBanQuyen, header bảo mật, bộ đếm đăng nhập sai sang SQL Server; 15.3 hiệu năng (seed 5.000 SV và đo), 15.4 kiểm stack compose đầy đủ, sao lưu/khôi phục, IIS, HTTPS.

## 7. Việc bạn cần làm khi thức dậy

1. Quyết định hướng cho Vitest (điều tra thêm thứ tự nạp chunk, hoặc chấp nhận để test FE cho màn hình mới ở trạng thái nợ).
2. Trả lời câu hỏi phạm vi BM theo cơ sở hay theo khoa (mục 5), vì quyết định này quyết định cách lọc đạo văn và duyệt đơn.
3. Trả lời các điểm "Quyết định tạm" (mục 5), đặc biệt E09 và quyền nhập phiếu.
4. Mở thử trên trình duyệt các màn hình mới: `/lich-cua-toi`, `/dot-datn/{id}/phien-bao-ve`, `/dot-datn/{id}/cham-diem`, nút "Dời" trên trang xếp lịch, dropdown GV.
5. Chọn thư viện Excel và xác nhận dùng ngx-echarts (cần `check-licenses`).
6. Xem lại commit trước khi push: không push gì trong phiên này.
