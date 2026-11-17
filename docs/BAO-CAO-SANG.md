# Báo cáo sáng – chạy tự động không giám sát

Các lần làm việc trong ngày 17/11. Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` (mục "KẾ HOẠCH CHẠY TỰ ĐỘNG", "Quyết định tạm – cần BA xác nhận", "Vấn đề mở") và `docs/PHAN-QUYEN.md`.

**Lưu ý quan trọng:** từ lượt chỉ đạo "A. Gỡ chặn Vitest / B. BA trả lời / C. Tiếp tục", công cụ Bash bị bộ phân loại an toàn trả lỗi tạm thời (không có kết luận) ở các lệnh có thay đổi file hoặc chạy build. Vì vậy **E09/B5 chưa có migration, chưa build, chưa test, chưa commit** (xem mục 3 và mục 6).

## 1. Trạng thái tổng

| Phần | Trạng thái | Ghi chú |
|---|---|---|
| A. Vitest | **Xong** (commit `15158d1`) | Nguyên nhân: ổ đĩa `c:` viết thường (Git Bash) lệch với `C:` khi nạp `vitest` → hai bản module. Sửa bằng `web/scripts/test.mjs`. 5/5 lần `npm test` xanh (23 file, 86 test) |
| Phần 11 | **Xong** | A1–A5, B6–B10 có commit |
| Phần 12 | Một phần | 12.1–12.7 xong. 12.8 `[~]`: trang chấm điểm, **PDF biên bản** (`8c10498`); còn Excel, bố cục máy tính bảng, liên kết giao diện, test FE |
| Phần 13 | Một phần | **13.1 backend xong** (`61b01f9`): bản cuối T21, GVHD xác nhận, Thư viện tiếp nhận T22, tham số hạn 14 ngày, nhắc việc `HanBanCuoi`. 13.2 `[~]` (G03/G05 chưa làm). 13.3 xong. 13.4–13.8 chưa làm |
| Phần 14 | Một phần | 14.1, 14.4 xong. 14.2 (ngx-echarts), 14.3 (Excel) chưa làm |
| Phần 15 | Một phần | 15.2 `[~]`: còn IDOR mở rộng trên PhienBanQuyen, header bảo mật, bộ đếm đăng nhập sai. 15.4 `[~]`, 15.5 có hướng dẫn. 15.1 (Playwright) và 15.3 (hiệu năng) chưa làm |

## 2. Đã commit trong các lượt làm việc (theo thứ tự)

- `15158d1` fix(web): gỡ chặn Vitest – chuẩn hóa ổ đĩa cho `ng test`. Test: web build/lint/format/test exit 0.
- `61b01f9` feat(ban-cuoi): bản cuối sau bảo vệ 13.1. Test: `BanCuoiTests` (4 test: luồng đầy đủ đến HOAN_TAT, quá hạn, phân quyền, nhắc việc không gửi trùng). Full suite trước commit: Domain 377/377, Integration 209/209, exit 0.
- `8c10498` PDF biên bản buổi bảo vệ (12.8, một phần).
- `bef3496` danh mục đề tài cho SV: chỉ đề tài đã duyệt của đợt SV có hồ sơ (BA 15.2).
- `f775bef` phạm vi Trưởng BM theo đề tài/khoa; seed thêm `tbm.duong.hn`, `tbm.cau.hcm` (BA 15.2).
- `554aded` cập nhật báo cáo sáng (lượt trước).

## 3. Chưa commit (đang trong working tree)

**E09 + B5 (quyền nhập phiếu)** – mã đã sửa, chưa build/test:
- `Erd06HoiDong.cs`: thêm `PhieuDiem.SVKhongGiaiTrinhDuoc` (cờ E09).
- `PhieuDiemRules.KiemTraNhanXet(diem, cờ, nhận xét, ngưỡng)`: nhận xét bắt buộc khi điểm < ngưỡng ĐATN (RuleSet, 5,5) hoặc có cờ; còn lại tùy chọn. Ngưỡng lấy từ `ThamSoTinhDiem.DiemDatDATN`.
- `ChamDiemService`: nộp và nhập hộ dùng quy tắc mới; nhận xét nhập hộ có thể trống khi không bắt buộc.
- Test cập nhật: `PhieuDiemRulesTests` (4 test E09 thay cho 2 test cũ), `ChamDiemTests` (kiểm E09 mới; thêm `PDT_mo_phien_va_chot_duoc_nhung_khong_nhap_phieu_diem`). Đây là thay đổi hành vi có chủ đích theo BA: trước đây nộp phiếu không có nhận xét luôn bị chặn.
- Migration `PhieuDiemSVKhongGiaiTrinh`: **chưa tạo**.
- Tài liệu: `PHAN-QUYEN.md` mục 6 (quyền nhập phiếu, cờ E09), `PROGRESS.md` (quyết định [E09], [B5]).

## 4. Test hiện tại

- Lần chạy đầy đủ gần nhất (bản dựng trước thay đổi E09): `dotnet build` exit 0; `dotnet test`: **Domain 377/377**, **Integration 209/209**, exit 0.
- Web (sau `15158d1`): build, lint, format:check, test (23 file, 86 test) đều exit 0; `npm test` 5/5 lần liên tiếp xanh.
- Chưa chạy lại: toàn bộ test sau thay đổi E09/B5 (không có khả năng chạy Bash lúc này).

## 5. Vấn đề mở

1. **Bash bị bộ phân loại trả lỗi tạm thời** (từ lượt chỉ đạo B). Ảnh hưởng: tạo migration E09, build, test, commit E09/B5. Cần chạy lại khi công cụ hoạt động.
2. **Cập nhật trạng thái bị mất trong truy vấn đơn dùng subquery `IQueryable`** (phát hiện khi làm phạm vi BM): đã khắc phục bằng materialize danh sách, nguyên nhân gốc chưa rõ (chưa xem SQL do EF sinh).
3. **15.2 còn lại**: IDOR mở rộng trên PhienBanQuyen, header bảo mật, bộ đếm đăng nhập sai.
4. Cảnh báo CA1725/CA1822/CA1861 có sẵn (không do lượt này gây ra; chưa sửa).
5. **Giao diện chưa có cờ E09**: cờ chỉ đến được qua API (`LuuPhieuDiemRequest.SVKhongGiaiTrinhDuoc`), chờ màn hình chấm điểm (12.8). Chưa chạy `npm run gen:api` vì không có màn hình mới nào dùng API mới.
6. **Tham số G01**: đặc tả ghi "chặn đẩy xét khi thiếu bản cuối là tham số, mặc định bật"; hiện luôn bật, chưa có tham số bật/tắt.

## 6. Quyết định tạm – cần BA xác nhận

Đã được BA trả lời và thực hiện:
- **Phạm vi Trưởng BM**: theo đề tài thuộc bộ môn; chưa có đề tài thì theo khoa của SV (`f775bef`).
- **Danh mục đề tài cho SV**: đề tài đã duyệt của đợt SV có hồ sơ, đúng cơ sở (`bef3496`).
- **Bản cuối (13.1)**: GVHD xác nhận trên `PhienBanQuyen`; yêu cầu nộp lại bắt buộc nhận xét và giữ CHO_BAN_CUOI; hạn `SoNgayNopBanCuoi` = 14 ngày lịch sau bảo vệ; nộp quá hạn bị chặn; nhắc việc gửi SV (`61b01f9`).
- **E09 và quyền nhập phiếu (chưa commit, xem mục 3)**: nhận xét bắt buộc khi điểm < 5,5 hoặc có cờ; thành viên HĐ có mặt nhập phiếu (kể cả GVHD ngồi HĐ); Thư ký nhập hộ; PĐT không nhập phiếu.

Còn chờ BA xác nhận:
- **G01**: có cần tham số bật/tắt cho chặn đẩy xét khi thiếu bản cuối không.
- **Xếp loại G05 (khi làm)**: ngưỡng mặc định Xuất sắc 3,60–4,00; Giỏi 3,20–3,59; Khá 2,50–3,19; Trung bình 2,00–2,49 – BA đối chiếu lại quy chế.

## 7. Nợ chưa làm (theo checklist)

- **12.8**: Excel kết quả; bố cục máy tính bảng; liên kết giao diện; test FE; cờ E09 trên màn hình.
- **13.2**: G03 (cột trạng thái chứng chỉ ngoại ngữ, GDQP, GDTC trong `ThongTinTienDoSV` và mẫu import Phần 6; chỉ cảnh báo, thiếu dữ liệu hiện "chưa có dữ liệu"). G05 (gợi ý hạ hạng): luật `XetTotNghiep.HaHang` đã có trong domain nhưng chưa nối vào danh sách xét; cần tính TC học lại từ `BangDiem.LanHoc > 1`, kỷ luật từ `KyLuatSV`, xếp loại từ GPA cuối với ngưỡng RuleSet. Nút đẩy xét trên giao diện.
- **13.4** khung đơn từ tổng quát; **13.5** quyết định; **13.6** hồ sơ liêm chính; **13.7** test G01–G05; **13.8** giao diện (Thư viện hàng đợi tiếp nhận, Hồ sơ của tôi, quản lý quyết định, nộp/xác nhận/tiếp nhận bản cuối).
- **14.2** dashboard (cần ngx-echarts, kiểm license); **14.3** Excel (cần chọn thư viện, kiểm license).
- **15.1** Playwright E2E; **15.2** IDOR/header/bộ đếm; **15.3** hiệu năng (seed 5.000 SV, đo); **15.4** kiểm stack compose đầy đủ, sao lưu/khôi phục, IIS, HTTPS.

## 8. Việc cần làm khi Bash hoạt động lại

1. `dotnet ef migrations add PhieuDiemSVKhongGiaiTrinh -p src/Upm.Infrastructure -s src/Upm.Api` (kiểm migration chỉ có AddColumn cho `PhieuDiem.SVKhongGiaiTrinhDuoc`).
2. `dotnet build Upm.sln` và `dotnet test Upm.sln` (exit 0).
3. Commit E09 + B5 (gồm `Erd06HoiDong.cs`, `PhieuDiemRules.cs`, `ChamDiemContracts.cs`, `ChamDiemService.cs`, `ChamDiemTests.cs`, `PhieuDiemRulesTests.cs`, migration mới + snapshot, `PHAN-QUYEN.md` phần E09/B5, `PROGRESS.md` phần [E09]/[B5]).
4. Trả lời các câu chờ BA ở mục 6. Xem lại commit trước khi push (không push trong phiên này).
