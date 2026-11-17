# Báo cáo sáng – chạy tự động không giám sát

Các lượt làm việc ngày 17/11. Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` (mục "KẾ HOẠCH CHẠY TỰ ĐỘNG", "Quyết định tạm – cần BA xác nhận", "Vấn đề mở") và `docs/PHAN-QUYEN.md`.

## 1. Trạng thái tổng

| Phần | Trạng thái | Ghi chú |
|---|---|---|
| A. Vitest | **Xong** (`15158d1`) | Nguyên nhân: ổ đĩa `c:` viết thường (Git Bash) lệch với `C:` khi nạp `vitest` → hai bản module. Sửa bằng `web/scripts/test.mjs`. 5/5 lần `npm test` xanh. Chưa kiểm chứng trên Linux thật |
| Phần 11 | **Xong** | A1–A5, B6–B10 có commit |
| Phần 12 | Một phần | 12.1–12.7 xong. **12.8 `[~]`**: PDF biên bản (`8c10498`); **cờ E09 trên màn hình chấm** (`21e8483`). Còn: xuất Excel, bố cục máy tính bảng, liên kết giao diện (routerLink), test FE cho trang chấm điểm |
| Phần 13 | Một phần | **13.1 backend xong** (`61b01f9`). **13.2 `[~]`**: G01 tham số bật/tắt (`a2b80af`), G03 cảnh báo chứng chỉ (`7683a56`), G05 xếp loại + gợi ý hạ hạng (`a2b80af`) đều có ở backend; còn nút đẩy xét và test FE trên giao diện. 13.3 xong. 13.4–13.8 chưa làm |
| Phần 14 | Một phần | 14.1, 14.4 xong. 14.2 (ngx-echarts), 14.3 (Excel) chưa làm |
| Phần 15 | Một phần | 15.2 `[~]`: còn IDOR mở rộng trên PhienBanQuyen, header bảo mật, bộ đếm đăng nhập sai. 15.4 `[~]`, 15.5 có hướng dẫn (chưa cập nhật cho 13.1–13.2). 15.1 và 15.3 chưa làm |

## 2. Đã commit trong lượt này (theo thứ tự)

- `15158d1` fix(web): gỡ chặn Vitest – chuẩn hóa ổ đĩa cho `ng test`.
- `61b01f9` feat(ban-cuoi): bản cuối sau bảo vệ 13.1 (T21, GVHD xác nhận, Thư viện tiếp nhận T22, nhắc việc). Test: `BanCuoiTests` (4 test).
- `fdfa4dc` feat(cham-diem): E09 nhận xét theo ngưỡng 5,5 và cờ không giải trình; PĐT không nhập phiếu (B4, B5). Migration `PhieuDiemSVKhongGiaiTrinh`.
- `db94f5c` docs(readme): ghi chú chạy `npm test` và sửa dòng bảng lệnh bị hỏng.
- `a2b80af` feat(tot-nghiep): G01 tham số `ChanXetKhiThieuBanCuoi`; G05 xếp loại theo GPA cuối và gợi ý hạ hạng (chỉ gợi ý).
- `7683a56` feat(import,tot-nghiep): G03 cột chứng chỉ trên ThongTinTienDoSV, mẫu import QLĐT, cảnh báo không chặn.
- `21e8483` feat(web): cờ E09 trên màn hình chấm; sinh lại `web/src/app/api` và `openapi/swagger.json` từ API cục bộ (gen:api).

Các commit trước trong ngày: `8c10498` (PDF biên bản), `bef3496` (danh mục đề tài SV), `f775bef` (phạm vi BM), `554aded` (báo cáo).

## 3. Test hiện tại

- `dotnet build Upm.sln`: exit 0 (lần gần nhất, sau G03).
- `dotnet test Upm.sln`: **Domain 395/395**, **Integration 210/210**, exit 0 (lần chạy đầy đủ gần nhất, nhóm G03 `7683a56`).
- Web (sau `21e8483`): `npm run build`, `npm run lint`, `npm run format:check`, `npm test` đều exit 0; test 23 file / 86 test. `npm run gen:api` exit 0.
- Chưa có test FE riêng cho cờ E09 trên trang chấm điểm.

## 4. Vấn đề mở (cần bạn xem)

1. **Cập nhật trạng thái bị mất trong truy vấn đơn dùng subquery `IQueryable`** (phát hiện khi làm phạm vi BM, `f775bef`): `DuyetDonDieuChinhAsync`, lần duyệt đầu trả 204 nhưng DB vẫn `ChoXuLy`. Khắc phục bằng cách materialize danh sách hồ sơ trước khi truy vấn ghi. **Nguyên nhân gốc chưa rõ** (chưa xem SQL do EF sinh).
2. **Cờ E09 chỉ đến được qua màn hình chấm** và chưa có test FE. Nhập hộ: ô nhận xét không còn bắt buộc phía client; server kiểm E09 và trả lỗi.
3. **15.2 còn lại**: IDOR mở rộng trên PhienBanQuyen, header bảo mật ở API, bộ đếm đăng nhập sai sang SQL Server.
4. **Kiểm chứng Linux chưa làm**: `web/scripts/test.mjs` chỉ đổi chữ ổ đĩa khi có; trên Linux không có ổ đĩa nên không đổi gì. WSL Ubuntu của máy không có Node gốc (npm trỏ về Windows), nên chưa chạy thử trên Linux thật.
5. **Cảnh báo CA1725/CA1822/CA1861** có sẵn trong `HoiDongService`, `LichBaoVeService`, `MoPhienService`, `PhongBaoVeService` (không do lượt này gây ra; chưa sửa).
6. **Cơ sở dữ liệu dev** đã được migrate tới migration mới nhất khi API cục bộ khởi động (để sinh client). Đây là DB dev, không phải DB test.
7. **Hướng dẫn sử dụng** (`docs/HUONG-DAN-SU-DUNG.md`) chưa mô tả luồng bản cuối (13.1), cờ E09, G01/G03/G05.

## 5. Quyết định tạm – cần BA xác nhận

Đã được BA trả lời và đã thực hiện:
- **Phạm vi Trưởng BM**: theo đề tài thuộc bộ môn; chưa có đề tài thì theo khoa của SV (`f775bef`).
- **Danh mục đề tài cho SV**: đề tài đã duyệt của đợt SV có hồ sơ, đúng cơ sở (`bef3496`).
- **Bản cuối (13.1)**: GVHD xác nhận trên `PhienBanQuyen`; yêu cầu nộp lại bắt buộc nhận xét và giữ CHO_BAN_CUOI; hạn `SoNgayNopBanCuoi` = 14 ngày lịch sau bảo vệ; nộp quá hạn bị chặn; nhắc việc gửi SV (`61b01f9`).
- **E09 (`fdfa4dc`)**: nhận xét bắt buộc khi nộp chỉ khi điểm dưới ngưỡng đạt (RuleSet `DiemDatDATN`, 5,5) hoặc thành viên đánh cờ "SV không giải trình được số liệu"; còn lại tùy chọn. Đây là thay đổi hành vi có chủ đích: trước đây nộp không có nhận xét luôn bị chặn.
- **Quyền nhập phiếu (B5, `fdfa4dc`)**: thành viên HĐ có mặt (kể cả GVHD ngồi HĐ) nhập phiếu; Thư ký nhập hộ có cờ NhapHo; PĐT không nhập phiếu, chỉ mở phiên và chốt.
- **G01 (`a2b80af`)**: thêm tham số `RuleSet.ChanXetKhiThieuBanCuoi`, mặc định bật.

Chờ BA đối chiếu / xác nhận:
- **G05 ngưỡng xếp loại** (`a2b80af`): Xuất sắc ≥ 3,60; Giỏi ≥ 3,20; Khá ≥ 2,50; còn lại Trung bình (`NguongXepLoaiXuatSac/Gioi/Kha` trong RuleSet). **Chờ BA đối chiếu quy chế.** Gợi ý hạ hạng chỉ là gợi ý cho PĐT.
- **G05 vi phạm liêm chính**: chưa có dữ liệu (chờ 13.6), tạm coi là không vi phạm.
- **G03** (`7683a56`): ô chứng chỉ trống = "chưa có dữ liệu" (chỉ cảnh báo, không chặn đẩy xét).

## 6. Nợ chưa làm (theo checklist)

- **12.8**: xuất Excel kết quả; bố cục máy tính bảng; liên kết giao diện tới trang chấm điểm (routerLink, lỗi Vitest đã gỡ nên có thể làm); test FE.
- **13.2**: nút đẩy xét tốt nghiệp trên giao diện; hiển thị cảnh báo chứng chỉ và gợi ý hạ hạng; test FE.
- **13.4** khung đơn từ tổng quát; **13.5** quyết định; **13.6** hồ sơ liêm chính (dữ liệu vi phạm liêm chính cho G05); **13.7** test G01–G05; **13.8** giao diện (Thư viện hàng đợi tiếp nhận, Hồ sơ của tôi, quản lý quyết định, nộp/xác nhận/tiếp nhận bản cuối).
- **14.2** dashboard (cần ngx-echarts, kiểm license); **14.3** Excel (cần chọn thư viện, kiểm license).
- **15.1** Playwright E2E; **15.2** IDOR/header/bộ đếm; **15.3** hiệu năng (seed 5.000 SV, đo); **15.4** kiểm stack compose đầy đủ, sao lưu/khôi phục, IIS, HTTPS; **15.5** cập nhật hướng dẫn cho 13.1–13.2 và cờ E09.

## 7. Việc cần làm khi thức dậy

1. Trả lời các câu chờ BA ở mục 5, đặc biệt ngưỡng G05 (quy chế) và cờ E09.
2. Xem lại commit trước khi push (không push trong phiên này): `15158d1`, `61b01f9`, `fdfa4dc`, `db94f5c`, `a2b80af`, `7683a56`, `21e8483`, và commit báo cáo này.
3. Chạy thử trên trình duyệt: trang chấm điểm (cờ E09), trang xét tốt nghiệp (chưa có giao diện đẩy xét).
4. Tiếp tục checklist theo thứ tự còn lại: 12.8 phần còn lại → 13.2 giao diện → 13.4–13.8 → 14 → 15.2 phần còn lại → 15.3–15.5.
