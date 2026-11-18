# Báo cáo sáng – chạy tự động không giám sát

Phiên làm việc ngày 18/11/2026 (tiếp nối các lượt ngày 17/11). Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md`.

## 1. Trạng thái tổng

| Phần | Trạng thái | Commit | Ghi chú |
|---|---|---|---|
| 12.8 Excel bảng điểm | **Xong** | `663b312` (đầu phiên) | Xuất xlsx, nút xuất, liên kết trang chấm, CSS máy tính bảng |
| 13.2 Xét tốt nghiệp | **Xong** | `3f776d7` | Trang `dot-datn/:id/xet-tot-nghiep`, nút đẩy xét (xuất xlsx, quyết định tạm), cảnh báo G03, gợi ý G05, test FE + BE |
| 13.4 Khung đơn tổng quát | **Một phần** | `6da787b` | `CauHinhLuongDon`, loại TamDung (C03) đi qua T05, hộp đơn chờ xử lý. Còn: chuyển đơn cũ, đính kèm, nhắc hạn |
| 13.5 Quyết định | **Một phần** | `1c21a3d` | Danh sách, chi tiết, tạo quyết định đã gắn số, gắn scan một lần. Còn: gắn đối tượng, điều chỉnh, giao diện tạo |
| 13.6 Liêm chính (D11, G06) | **Một phần** | `3468aa5` | Mở tự động khi vượt ngưỡng đạo văn; PĐT ghi nhận, kết luận, đính kèm; hậu kiểm sau tốt nghiệp; vi phạm nối G05 |
| 13.7 Test và ma trận quyền | **Xong** | `b347618` | Ma trận quyền 18 ca cho endpoint phần 13 |
| 13.8 Giao diện | **Một phần** | `b347618` | Khu PĐT `quan-ly-pdt`: hộp đơn, liêm chính, quyết định (danh sách). Còn: Thư viện, Hồ sơ của tôi (SV), tạo quyết định và tải scan |
| 14.1, 14.4 | Xong (phiên trước) | — | Thống kê đợt và test số liệu |
| 14.2 Dashboard | **Một phần** | (commit cuối phiên) | `dot-datn/:id/thong-ke`: ngx-echarts 21.0.0, echarts 6.0.0; license đạt. Còn: dashboard Lãnh đạo Khoa/BM |
| 14.3 Báo cáo Excel | **Xong (backend)** | `51ba9f4` | Xét giao, phân công, lịch bảo vệ, hoãn/làm lại; phạm vi qua IScopeFilter. Chưa có nút trên giao diện |
| 15.2 Bảo mật | **Một phần** | `4fd25a2` | Header bảo mật API; bộ đếm đăng nhập sai sang SQL Server; IDOR tải phiên bản; **sửa lỗi 500 khi tải tệp** |
| 15.4 Đóng gói/kiểm Linux | **Một phần** | — | `npm test` trong container Linux: 26/28 file chạy đạt, 2 file timeout worker (container chậm) |
| 15.5 Hướng dẫn và nguyên nhân gốc | **Một phần** | `be4b5ff` | **Đã tìm và sửa nguyên nhân gốc** mất cập nhật (xem mục 3). Hướng dẫn đã cập nhật |
| 15.1 Playwright E2E | **Chưa làm** | — | Cần tải trình duyệt và dựng cả API + web; để phiên sau |
| 15.3 Hiệu năng | **Chưa làm** | — | Cần seed 5.000 SV/đợt và đo; để phiên sau |

## 2. Commit trong phiên này (theo thứ tự)

- `3f776d7` feat(13.2): trang xét tốt nghiệp, nút đẩy xét (xuất xlsx, quyết định tạm), cảnh báo G03, gợi ý G05.
- `6da787b` feat(13.4): khung đơn tổng quát, TamDung (C03) qua T05, hộp đơn chờ xử lý.
- `1c21a3d` feat(13.5): quản lý tập trung quyết định.
- `3468aa5` feat(13.6): hồ sơ liêm chính (D11, G06).
- `b347618` feat(13.7,13.8): ma trận quyền phần 13 và khu quản lý PĐT (hộp đơn, liêm chính, quyết định).
- `4fd25a2` feat(15.2): header bảo mật, bộ đếm đăng nhập trong SQL Server, sửa lỗi tải tệp phiên bản.
- `51ba9f4` feat(14.3): báo cáo Excel theo đợt cho PĐT.
- `be4b5ff` fix(15.5): sửa gốc mất cập nhật `DonTu` khi duyệt điều chỉnh; cập nhật hướng dẫn sử dụng.
- Commit cuối phiên: 14.2 (dashboard ngx-echarts) và báo cáo này.

## 3. Nguyên nhân gốc đã xác định (15.5)

Lỗi "204 nhưng DB vẫn ChoXuLy" (duyệt đổi GVHD/đề tài): EF Core áp `AsNoTracking()` của **bất kỳ phần nào** trong cây truy vấn lên cả truy vấn ngoài. Subquery phạm vi `scope.LocAsync(db.SVTrongDot.AsNoTracking(), ...)` làm đơn trả về **Detached**, gán trạng thái không được ghi, API vẫn trả 204.

Bằng chứng: log SQL (không có `UPDATE [DonTu]`), `db.Entry(don).State` = Detached ngay sau truy vấn; bỏ `AsNoTracking` trong subquery thì Unchanged → Modified và test B08 đạt. Đã sửa gốc, rà 67 chỗ dùng `LocAsync(...AsNoTracking())`, không có đường ghi nào khác bị ảnh hưởng.

Phát hiện thêm trong 15.2: `TaiPhienBanAsync` trả 500 cho **chính SV** vì kiểu MIME lưu rỗng (client gửi thiếu). Đã sửa: kiểu lưu suy từ đuôi đã kiểm chữ ký, và dự phòng `application/octet-stream` cho bản ghi cũ.

## 4. Test hiện tại

- `dotnet build Upm.sln`: exit 0.
- `dotnet test Upm.sln` (lần đầy đủ gần nhất, sau 14.3): **Domain 421/421**, **Integration 246/246**, exit 0.
- Web (sau 14.2): `npm run lint` exit 0, `npm run build` exit 0, `npm test` **29 file / 114 test** đạt. `npm run gen:api` exit 0 sau mỗi endpoint mới.
- `scripts\check-licenses.cmd`: exit 0 (sau khi thêm ngx-echarts/echarts).
- Linux (container `node:22-bookworm-slim`, bản xuất từ git): 26/28 file đạt (99 test); 2 file không khởi động được worker `forks` (timeout), nên Vitest thoát 1. Lỗi esbuild "deadlock" tránh được bằng `docker run -i`. Đây là vấn đề hiệu năng môi trường (container rất chậm), chưa phải lỗi logic. **Chưa xanh hoàn toàn trên Linux.**

## 5. Vấn đề mở (cần bạn xem)

1. **Linux 15.4**: chạy lại trên máy có nhiều CPU/RAM hơn, hoặc tăng thời gian chờ worker của Vitest.
2. **Dữ liệu dev**: DB `Upm` đã được migrate tới migration mới nhất khi API cục bộ khởi động (để sinh client). Đây là DB dev, không phải DB test.
3. **Cờ E09, bản cuối, liêm chính, quyết định, hộp đơn**: đã có API và trang PĐT, nhưng phần giao diện của SV và Thư viện (13.8) chưa làm.
4. **Test hậu kiểm G06** chỉ kiểm nhánh chưa tốt nghiệp (422) và luật (`LiemChinhRulesTests`); chưa có test end-to-end tới HOAN_TAT.
5. **`scripts/fetch-openapi.mjs`** vẫn chỉ cảnh báo và dùng lại `swagger.json` cũ khi API không chạy (exit 0). Nên đổi thành lỗi.
6. **Bộ đếm đăng nhập**: dọn khóa hết hạn chỉ khi có lần sai mới (nợ nhỏ).

## 6. Quyết định tạm – cần BA xác nhận

Đã được BA trả lời và đã thực hiện (phiên trước): phạm vi Trưởng BM; danh mục đề tài cho SV; bản cuối 13.1; E09; quyền nhập phiếu B5; G01.

Trong phiên này (chưa có BA xác nhận):
- **Nút «Đẩy xét» (13.2)**: đặc tả chỉ ghi «đẩy sang xét tốt nghiệp». Chọn: nút chỉ **xuất danh sách** (Excel), **không đổi trạng thái** hồ sơ.
- **Khung đơn (13.4)**: luồng duyệt **một bước** theo loại; TamDung → Phòng ĐT, 7 ngày; đồng ý C03 chuyển T05 (điều kiện SV nghỉ học tạm thời do máy trạng thái kiểm).
- **Quyết định (13.5)**: quyết định tạo ở đây đã gắn số (`DaKhoaDuLieu = true`); bản scan chỉ gắn một lần.
- **G05 ngưỡng UTC-2021** (BA đã đối chiếu TT 08/2021): Xuất sắc 3,60–4,00; Giỏi 3,20–<3,60; Khá 2,50–<3,20; TB 2,00–<2,50. Hạ hạng chỉ Xuất sắc→Giỏi và Giỏi→Khá. **UTC-2026 chờ quy chế mới.**

## 7. Nợ chưa làm (chi tiết trong PROGRESS «Nợ kỹ thuật»)

- 13.4: chuyển các đơn cũ (gia hạn, xin dừng, đổi đề tài…) sang khung chung; luồng nhiều bước; đính kèm và nhắc hạn đơn; job tự quay lại khi hết hạn tạm dừng.
- 13.5: gắn đối tượng quyết định qua API; luồng điều chỉnh; giao diện tạo quyết định (cần danh sách cơ sở cho FE).
- 13.6: nhiều tệp đính kèm; nhắc hạn xử lý hồ sơ liêm chính.
- 13.8: Thư viện hàng đợi tiếp nhận; «Hồ sơ ĐATN của tôi» (SV); nút tải báo cáo Excel trên giao diện.
- 14.2: dashboard Lãnh đạo Khoa, Trưởng BM; nhóm theo khoa.
- 15.1 E2E Playwright; 15.3 hiệu năng (5.000 SV/đợt); 15.4 kiểm stack compose đầy đủ, sao lưu/khôi phục, IIS, HTTPS.
- 15.5: hướng dẫn chi tiết cho màn hình chưa có giao diện.

## 8. Việc cần làm khi thức dậy

1. Xác nhận các quyết định tạm ở mục 6, đặc biệt **nút «Đẩy xét»** và **luồng một bước** của khung đơn.
2. Xem lại commit trước khi push (không push trong phiên này): từ `3f776d7` đến commit cuối phiên.
3. Chạy thử trên trình duyệt: trang xét tốt nghiệp, hộp đơn C03, hồ sơ liêm chính, thống kê đợt.
4. Chạy `npm test` trong container Linux trên máy có tài nguyên đủ, để đóng mục 15.4.
5. Tiếp tục checklist: 13.8 (Thư viện, Hồ sơ của tôi), 15.1 E2E, 15.3 hiệu năng.
