# Báo cáo sáng – chạy tự động không giám sát

Cửa sổ làm việc: phiên 17/11 (lần 1: 00:00 → 03:00; lần 2: tiếp tục theo chỉ đạo BA cho 15.2). Mọi commit ở nhánh `main`, cục bộ, **chưa push**. Chi tiết từng mục và quyết định: `docs/PROGRESS.md` (mục "KẾ HOẠCH CHẠY TỰ ĐỘNG", "Quyết định tạm – cần BA xác nhận", "Vấn đề mở") và `docs/PHAN-QUYEN.md`.

## 1. Trạng thái tổng

| Phần | Trạng thái | Ghi chú |
|---|---|---|
| Phần 11 (kể cả 11.6b) | **Xong** | A1–A5, B6–B10 có commit (mục 2) |
| Phần 12 | Một phần | 12.1–12.7 xong (backend + test). 12.8 `[~]`: có trang chấm điểm và **PDF biên bản** (commit `8c10498`); còn Excel, bố cục máy tính bảng, liên kết giao diện, test FE |
| Phần 13 | Một phần nhỏ | 13.3 xong (backend). 13.2 `[~]`: thiếu dữ liệu nguồn cho G03 (chứng chỉ) và G05 (xếp loại), chưa có nút đẩy xét trên giao diện. **13.1 chưa bắt đầu** (xem mục 6). 13.4–13.8 chưa làm |
| Phần 14 | Một phần | 14.1 và 14.4 xong (backend). 14.2 (ngx-echarts) và 14.3 (Excel) chưa làm vì cần gói mới và kiểm license |
| Phần 15 | Một phần | 15.2 `[~]`: rà soát xong 22 endpoint, vá lỗ hổng phạm vi, **phạm vi Trưởng BM và danh mục đề tài SV đã theo chỉ đạo BA**; còn IDOR mở rộng trên PhienBanQuyen, header bảo mật, bộ đếm đăng nhập. 15.4 `[~]`, 15.5 hướng dẫn theo vai trò. 15.1 và 15.3 chưa làm |

## 2. Đã xong (kèm mã commit)

Phiên trước (đã có trong báo cáo cũ):
- Phần 11: A1 `fe2ab35`; A2 vitest `92b29f6`; A3 giờ các ca `9307156` (+ format `2c2a8fd`); A4 dời lịch `63b9a22`; A5 dropdown GV `b4ccbff`; B6/B7/B9 phiên bảo vệ `b0b0355`; B8/B10 lịch của tôi `4bf2d09`.
- Kế hoạch và ghi chú: `d5f96ae`, `b9d1c7f`, `7ee337c`.
- 12.1 phiếu điểm `61cd3ae`; 12.2 E07 `4af2b1e`; 12.4 biên bản, 12.5 chốt, 12.6 sửa điểm và phúc khảo `e188e0b`; 12.8 (một phần) trang chấm điểm `117a43d`.
- 13.2 (một phần) và 13.3 `52bebaf`; 14.1 và 14.4 `64f7709`; 15.4 Docker `e681953`; 15.2 kiểm phân quyền và 15.5 hướng dẫn `3548d58`.
- 12.7 quy tắc chốt qua API (T15 trực tuyến, thành viên vắng mặt) `2570878`.
- 15.2 rà soát 22 endpoint và vá 2 lỗ hổng phạm vi `368f78f`; cập nhật báo cáo `cf490ae`.

Phiên này (theo chỉ đạo BA):
- **Phạm vi Trưởng BM** `f775bef`: đề tài thuộc bộ môn của mình, hoặc chưa có đề tài và SV thuộc khoa của bộ môn. Áp trong `ScopeFilter` và mọi chỗ lọc BM (phân công, gợi ý GVHD, đơn điều chỉnh, đơn tiến độ, quyển, đạo văn, bản bảo vệ, thay GVĐD). Seed thêm `tbm.duong.hn` (cùng khoa, khác bộ môn) và `tbm.cau.hcm` (khác cơ sở). Phân công: đề tài gắn vào hồ sơ phải thuộc bộ môn của người phân công.
- **Danh mục đề tài cho SV** `bef3496`: SV chỉ thấy đề tài đã duyệt của đợt mà SV có hồ sơ; đợt khác và cơ sở khác: rỗng.
- **PDF biên bản** `8c10498` (12.8 một phần): `GET api/v1/lich-bao-ve/{id}/bien-ban/pdf`, chỉ thành viên Hội đồng còn hiệu lực của buổi.

## 3. Test hiện tại

- `dotnet build Upm.sln`: exit 0.
- `dotnet test Upm.sln`: **Domain 377/377**, **Integration 205/205**, exit 0 (lần chạy đầy đủ gần nhất, sau commit `8c10498`).
- Web: không đổi file web trong phiên này, nên không chạy lại `npm`. Lần gần nhất: build, lint, format đạt; `npm test` 86/86 (xem mục 4, mục 1).
- Test mới có trong phiên: `Truong_BM_khac_bo_mon_hoac_khac_co_so_bi_coi_la_khong_tim_thay`, `Ho_so_chua_co_de_tai_thi_BM_cung_khoa_thay_va_BM_khac_co_so_khong_thay`, `Don_tien_do_chi_BM_cua_bo_mon_co_de_tai_duyet_duoc`, `Truong_BM_khac_bo_mon_khong_gan_de_tai_cua_bo_mon_khac_vao_ho_so`, `SV_chi_thay_de_tai_da_duyet_cua_dot_minh_khong_thay_dot_khac`, `SV_ha_noi_khong_thay_de_tai_cua_dot_co_so_khac`, và phần PDF trong `BienBanTests`.

## 4. Vấn đề mở (cần bạn xem)

1. **Vitest "failed to find the runner"** (chặn test FE cho màn hình mới và liên kết tới trang chấm điểm). Chi tiết: `docs/PROGRESS.md`, mục "Vấn đề mở". Chưa xác định nguyên nhân gốc.
2. **Cập nhật trạng thái bị mất trong truy vấn đơn dùng subquery `IQueryable`** (phát hiện khi làm phạm vi BM): `DuyetDonDieuChinhAsync` có subquery lồng, lần duyệt đầu trả 204 nhưng DB vẫn `ChoXuLy`. Đã khắc phục bằng cách materialize danh sách hồ sơ trước khi truy vấn ghi. **Chưa rõ nguyên nhân gốc** (chưa xem SQL do EF sinh ra). Các truy vấn chỉ đọc dùng subquery vẫn đúng.
3. **15.2 còn lại**: IDOR mở rộng trên PhienBanQuyen, header bảo mật ở API, bộ đếm đăng nhập sai (chuyển sang SQL Server).
4. Cảnh báo CA1725/CA1822/CA1861 có sẵn trong `HoiDongService`, `LichBaoVeService`, `MoPhienService`, `PhongBaoVeService` (không do phiên này gây ra; chưa sửa).
5. Điểm quá trình khi chốt: GVHD lấy từ `YKienGVHD.DiemGVHD`, GVĐD lấy từ `KetQuaDocDuyet.DiemGVDD`. Thiếu một trong hai thì không cho chốt.

## 5. Quyết định tạm – cần BA xác nhận

Đã được BA trả lời và chốt (không còn cần xác nhận):
- **Phạm vi Trưởng BM**: theo đề tài thuộc bộ môn; chưa có đề tài thì theo khoa của SV (commit `f775bef`).
- **Danh mục đề tài cho SV**: đề tài đã duyệt của đợt SV đang có hồ sơ, đúng cơ sở (commit `bef3496`).

Còn chờ BA xác nhận:
- **E09**: nhận xét bắt buộc khi NỘP phiếu (đặc tả E09 là HĐ đánh trượt khi SV không giải trình được số liệu).
- **Quyền nhập phiếu**: theo tư cách thành viên Hội đồng có mặt. Chưa có mã quyền riêng trong `docs/PHAN-QUYEN.md`.
- **Thư ký nhập hộ**: chỉ cho thành viên có mặt chưa nộp; phiếu được đánh dấu nhập hộ và nộp luôn.
- **Điểm quá trình của SV vắng không lý do** (E07): ghi 0. KHÔNG ĐẠT vẫn đúng vì điểm quá trình tối đa < 5,5 khi điểm bảo vệ = 0.
- **Sửa điểm sau chốt (F06)**: không được làm đổi đạt/không đạt; trường hợp đó bị chặn (chưa có quy trình).
- **Phúc khảo (F05)**: chỉ tạo đơn chờ xử lý; quy trình xử lý đơn chưa có.
- **G04 (thời gian học tối đa)**: thiếu thông tin tiến độ của SV thì CHẶN làm lại (không đoán).
- **GPA đẩy xét tốt nghiệp (G02)**: ưu tiên GPA chính thức (ThongTinTienDoSV), không có thì dùng GPA tích lũy của bản chụp xét gần nhất.
- **Giờ các ca** cấu hình theo đợt (bảng `CaBaoVe`), không theo cơ sở hay phòng.
- **Dời lịch** giữ nguyên Hội đồng; chỉ dời buổi DuKien khi HĐ chưa mở phiên.
- **PDF biên bản**: một biên bản cho một buổi (một SV); chữ ký Chủ tịch để trống, chưa có chữ ký số.

## 6. Nợ chưa làm (theo thứ tự ưu tiên đề xuất)

- **13.1 Sau bảo vệ** (chưa bắt đầu): SV DAT nộp bản sửa PDF → T21 → GVHD xác nhận → Thư viện tiếp nhận (LuuTruThuVien, MaLuuTru) → T22; thiếu bản cuối thì chặn đẩy xét. Cần chốt thiết kế dữ liệu xác nhận của GVHD và trạng thái T21/T22 trước khi viết (đặc tả và `docs/thiet-ke.md`). Không làm dở để tránh lệch thiết kế.
- 12.8: Excel kết quả; bố cục máy tính bảng; liên kết giao diện (chờ Vitest); test FE.
- 13.2: G03 (cần dữ liệu chứng chỉ), G05 (cần dữ liệu xếp loại/học lại đầu vào); nút đẩy xét trên giao diện.
- F07 trừ điểm vi phạm (cột `TruDiemViPhamPct` có sẵn, chưa có API nhập và chưa áp dụng vào chốt).
- Xuất Excel (12.6, 14.3): cần chọn thư viện và kiểm license (`scripts/check-licenses.cmd`).
- Dashboard (14.2): cần ngx-echarts (gói mới, kiểm license).
- Phần 13: 13.4 khung đơn từ tổng quát, 13.5 quyết định, 13.6 hồ sơ liêm chính, 13.7 test G01–G05, 13.8 giao diện.
- Phần 15: 15.1 Playwright E2E (gói mới); 15.2 IDOR/header/bộ đếm (mục 4); 15.3 hiệu năng (seed 5.000 SV và đo); 15.4 kiểm stack compose đầy đủ, sao lưu/khôi phục, IIS, HTTPS.

## 7. Việc bạn cần làm khi thức dậy

1. Quyết định hướng cho Vitest (điều tra thêm thứ tự nạp chunk, hoặc chấp nhận để test FE cho màn hình mới ở trạng thái nợ).
2. Trả lời các điểm còn chờ ở mục 5, đặc biệt E09 và quyền nhập phiếu.
3. Chốt thiết kế 13.1 (dữ liệu GVHD xác nhận bản sửa, trạng thái T21/T22) để làm tiếp.
4. Xem lại commit trước khi push: không push gì trong phiên này. Commit mới: `f775bef`, `bef3496`, `8c10498`, và commit báo cáo này.
5. Mở thử trên trình duyệt các màn hình mới: `/lich-cua-toi`, `/dot-datn/{id}/phien-bao-ve`, `/dot-datn/{id}/cham-diem`, nút "Dời" trên trang xếp lịch, dropdown GV.
6. Chọn thư viện Excel và xác nhận dùng ngx-echarts (cần `check-licenses`).
