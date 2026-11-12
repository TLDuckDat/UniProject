# Ma trận phân quyền – UPM (để BA rà soát)

Nguồn trong code: `src/Upm.Domain/PhanQuyen/Quyen.cs` (`Quyen`, `BangQuyen`). Unit test
`MaTranPhanQuyenTests` so khớp bảng dưới với code – **đổi code mà quên sửa tài liệu (hoặc ngược lại) thì test đỏ**.

Ký hiệu: **✔** = có quyền · **✔⚠** = đang cấp nhưng là SUY ĐOÁN, cần BA xác nhận · **⚠** = đang KHÔNG cấp, cần BA xác nhận
có nên cấp không · ô trống = không có quyền.

Quyền chức năng chỉ trả lời "được làm loại thao tác này không". **Dữ liệu nào** thì do phạm vi vai trò quyết định
(`TaiKhoanVaiTro`: cơ sở → khoa → bộ môn, NULL = rộng hơn) và vai trò trên từng SV (mục 3).

## 1. Ma trận Vai trò × Quyền

| Quyền | `QuanTri` | `PhongDaoTao` | `LanhDaoKhoa` | `TruongBoMon` | `GiaoVu` | `GiangVien` | `SinhVien` | `ThuVien` | Phạm vi áp dụng | Use case |
|---|---|---|---|---|---|---|---|---|---|---|
| `TaiKhoan.QuanLy` | ✔ | | | | | | | | Toàn trường | UC-1 Quản lý tài khoản, phân quyền |
| `RuleSet.QuanLy` | ✔ | | | | | | | | Toàn trường | UC-1 Quản lý RuleSet theo khóa |
| `DanhMuc.QuanLy` | ✔ | | | | | | | | Toàn trường | UC-1 (danh mục cơ sở/khoa/bộ môn – mục Actor) · Phần 11 P5: danh mục phòng bảo vệ |
| `AuditLog.Xem` | ✔ | ✔⚠ | | | | | | | QuanTri: toàn trường · PĐT: cơ sở | UC-5 Sửa điểm sau chốt (bắt buộc log) |
| `Dot.QuanLy` | | ✔ | | | | | | | Cơ sở | UC-1 Mở đợt, cấu hình mốc & tham số |
| `XetDieuKien.Chay` | | ✔ | | | | | | | Cơ sở | UC-1 Xét điều kiện giao · UC-4 Xét bảo vệ K1–K6 |
| `QuyetDinh.GhiNhan` | | ✔ | | | | | | | Cơ sở | UC-1 QĐ giao · UC-4 QĐ thành lập HĐ · UC-5 QĐ sửa điểm |
| `DeTai.DeXuat` | | | | | | ✔ | ✔ | | GV: bộ môn của mình · SV: bản thân | UC-2 Đề xuất đề tài / SV tự đề xuất |
| `DeTai.Duyet` | | | ✔⚠ | ✔ | | | | | TBM: bộ môn · LĐK: khoa | UC-2 Duyệt đề tài |
| `PhanCong.QuanLy` | | | ⚠ | ✔ | | | | | Bộ môn | UC-2 Phân công GVHD/GVĐD, duyệt vượt quota, đổi GVHD |
| `HoiDong.DeXuat` | | | ✔ | | | | | | Khoa | UC-4 Đề xuất Hội đồng |
| `LichBaoVe.Xep` | | | | | ✔ | | | | Khoa | UC-4 Xếp lịch bảo vệ (phòng, ca) |
| `HoiDong.MoPhien` | | ✔ | | | ✔ | | | | Cơ sở | UC-4 Mở phiên, điểm danh, quorum, K1 tại ngày bảo vệ (E02, E12), ghi vắng (E06, E07) |
| `Diem.Chot` | | ✔ | | | | | | | Cơ sở | UC-5 Chốt điểm ĐATN |
| `Diem.SuaSauChot` | | ✔ | | | | | | | Cơ sở (bắt buộc số QĐ + log) | UC-5 Sửa điểm sau khi chốt |
| `SinhVien.Xem` | ✔⚠ | ✔ | ✔ | ✔⚠ | ✔⚠ | ✔⚠ | | | Theo phạm vi vai trò (cơ sở / khoa / bộ môn) | UC-1…UC-4 tra cứu SV |
| `BaoCao.Xem` | | ✔ | ✔ | | ⚠ | | | | PĐT: cơ sở · LĐK: khoa | Actor: Lãnh đạo Khoa xem báo cáo |
| `HoSo.CuaToi` | | | | | | | ✔ | | Bản thân | UC-1…UC-5 phía SV (xem kết quả, nộp, gửi đơn) |
| `ThuVien.TiepNhan` | | | | | | | | ✔ | Cơ sở | UC-5 Tiếp nhận, lưu trữ bản cuối |

## 2. Các ô ⚠ – câu hỏi cho BA

1. **Bảng vai trò → quyền**: Giáo vụ có xem báo cáo (`BaoCao.Xem`) không? Lãnh đạo Khoa có được phân công GVHD
   (`PhanCong.QuanLy`) hay chỉ duyệt đề tài (`DeTai.Duyet` – đang cấp tạm)? GV thường có xem danh sách SV cả khoa
   (`SinhVien.Xem` – đang cấp tạm theo phạm vi khoa) hay chỉ SV mình hướng dẫn/đọc duyệt?
2. **Đăng nhập**: trường có SSO (CAS/LDAP/Microsoft 365) cần tích hợp không? Chính sách mật khẩu, khóa tài khoản?
3. **Trưởng Bộ môn** có được xem toàn bộ SV của khoa (để phân công) hay chỉ SV đã được gán vào bộ môn?
   (Hiện phạm vi bộ môn không thấy SV qua tra cứu – chỉ thấy qua phân công.)

Ngoài ra: Quản trị có cần xem dữ liệu SV (`SinhVien.Xem` ✔⚠) hay chỉ quản trị hệ thống? Phòng ĐT có xem toàn bộ
AuditLog của cơ sở (`AuditLog.Xem` ✔⚠)?

## 3. Quyền theo vai trò trên từng SV (không nằm trong ma trận)

Kiểm qua `IQuyenTrenSV` trên từng hồ sơ `SVTrongDot`, KHÔNG phụ thuộc vai trò hệ thống:

| Kiểm tra | Nguồn dữ liệu | Dùng cho |
|---|---|---|
| `LaGVHD` | `PhanCong` (VaiTro = GVHD, còn hiệu lực) | Chấm tiến độ, điểm GVHD, đồng ý/không đồng ý bảo vệ (UC-3) |
| `LaGVDD` | `PhanCong` (VaiTro = GVDD, còn hiệu lực) | Đọc duyệt, điểm GVĐD, yêu cầu sửa gấp (UC-3) |
| `LaThanhVienHoiDong` | `LichBaoVe` + `ThanhVienHoiDong` | Chấm phiếu điểm, biên bản, mở/chốt phiên (UC-4) |
| `LaChinhSV` | `SVTrongDot.SinhVienId` | SV thao tác trên hồ sơ của chính mình |

## 4. Ma trận trên hồ sơ SV (Phần 8–10)

Kiểm bởi `PhanQuyenHoSoMatrixTests`. ✔ = được phép (200) · ✘ = bị từ chối (403, mã `UPM_PERMISSION_DENIED` hoặc `UPM_CHI_*`) · — = chưa kiểm trong ma trận.
Từ chối theo đối tượng luôn là 403, không dùng 404 hay 422, để SV hay GV ngoài không dò được hồ sơ của người khác.

| Thao tác | SV chính chủ | SV khác | GVHD | GVĐD | Đồng HD | GV ngoài | PĐT | TBM |
|---|---|---|---|---|---|---|---|---|
| Xem phiếu giao nhiệm vụ | ✔ | ✘ | ✔ | ✘ | ✘ | ✘ | ✔ | ✔ |
| Lập/sửa phiếu | ✘ | ✘ | ✔ | ✘ | ✘ | ✘ | — | — |
| Xem lịch sử quyển | ✔ | ✘ | ✔ | ✔ | ✘ | ✘ | ✔ | ✔ |
| Nộp quyển | — | ✘ | ✘ | — | — | — | — | — |
| Ý kiến GVHD (D05) | ✘ | — | — | ✘ | ✘ | — | — | — |
| Đọc duyệt quyển (D06–D10) | — | — | ✘ | — | ✘ | ✘ | — | — |
| Nhận xét báo cáo tiến độ (không điểm) | ✘ | — | — | ✘ | ✔ | ✘ | — | — |
| Chấm điểm báo cáo tiến độ | — | — | ✔ | ✘ | ✘ | — | — | — |

Quy tắc áp dụng cho từng hồ sơ (hàm kiểm trong `TienDoService` và `QuyenService`):

- **Phiếu và báo cáo tiến độ**: SV chính chủ, GVHD còn hiệu lực, PĐT hoặc Trưởng BM trong cơ sở. GVĐD và đồng HD không xem.
- **Quyển (phiên bản)**: SV chính chủ, GVHD và GVĐD còn hiệu lực, PĐT hoặc Trưởng BM trong cơ sở. Đồng HD không đọc quyển.
- **Đồng hướng dẫn**: chỉ nhận xét báo cáo tiến độ, ghi vào cột `DongHDNhanXet` (không ghi đè nhận xét GVHD). Không chấm điểm.
- **Tệp đính kèm** (`GET api/v1/tep/{id}`, `GET api/v1/quyen/{id}/tai`): kiểm theo đối tượng sở hữu qua `ITruyCapTepService`. Báo cáo: thêm đồng HD để nhận xét. Biên bản và quyết định: chỉ PĐT hoặc Trưởng BM trong cơ sở. Tệp không gắn đối tượng nào → 422 `UPM_TEP_NOT_FOUND`.

⚠ Câu hỏi cho BA (bổ sung mục 2):
4. GVĐD có cần xem phiếu giao nhiệm vụ không? Hiện không.
5. Đồng hướng dẫn có cần đọc quyển để góp ý không? Hiện không; góp ý chỉ qua nhận xét báo cáo tiến độ.
6. (Phần 11) Đặc tả UC-4 ghi "Mở / chốt phiên: Thành viên Hội đồng", nhưng code chỉ cho `HoiDong.MoPhien` ở PĐT và Giáo vụ (vai trò GV không có quyền này). Chủ tịch/Thư ký/Ủy viên có cần tự mở phiên không, hay PĐT/Giáo vụ mở thay?
7. (Phần 11) Thành viên HĐ có cần xem LỊCH BẢO VỆ của cả đợt/HĐ mình không? Hiện `LichBaoVe.Xep` chỉ cho Giáo vụ, nên thành viên HĐ không thấy lịch qua API danh sách.

## 5. Phần 11 – thành viên Hội đồng trên từng lịch bảo vệ

Kiểm theo `ITruyCapTepService` (`KiemTraQuyenLichBaoVeAsync`) và `IQuyenHienTai` (không nằm trong ma trận §1). Thành viên HĐ là thành viên **còn hiệu lực** của Hội đồng của lịch (không bị thay thế theo E04); cả Chủ tịch, Thư ký và Ủy viên đều được tính như nhau khi kiểm quyền xem tệp.

Ký hiệu như §4. Cột "Hiện tại" là hành vi đang có trong code; "Đặc tả" là ý BA đã ghi.

| Thao tác (Phần 11) | SV chính chủ | SV khác | Chủ tịch | Thư ký | Ủy viên | GV ngoài HĐ | PĐT cùng cơ sở | PĐT khác cơ sở | Giáo vụ |
|---|---|---|---|---|---|---|---|---|---|
| Xem minh chứng vắng (`GET api/v1/lich-bao-ve/{id}/minh-chung`, `GET api/v1/tep/{id}`) | ✔ | ✘ | ✔ | ✔ | ✔ | ✘ | ✔ | ✘ | ✘ |
| Mở phiên (`POST api/v1/hoi-dong/{id}/mo-phien`) – hiện tại | — | — | ✘ | ✘ | ✘ | ✘ | ✔ | ✘ | ✔ |
| Mở phiên – đặc tả: thành viên HĐ | — | — | ⚠ | ⚠ | ⚠ | ✘ | ✔ | ✘ | ✔ |
| Ghi vắng E06/E07 (`POST api/v1/lich-bao-ve/{id}/vang`) | — | — | ✘ | ✘ | ✘ | ✘ | ✔ | ✘ | ✔ |
| Xem lịch bảo vệ (danh sách đợt) – hiện tại | — | — | ✘ | ✘ | ✘ | ✘ | ✔ | ✘ | ✔ |
| Chấm phiếu điểm, biên bản (sau 11.6 / Phần 12) | — | — | chưa làm | chưa làm | chưa làm | ✘ | — | — | — |

Ghi chú:
- "✘" với PĐT/Giáo vụ ở cột "Mở phiên", "Ghi vắng" là do quyền chức năng (vai trò), không do phạm vi; PĐT khác cơ sở bị chặn bởi phạm vi cơ sở của đợt/HĐ.
- Thành viên HĐ đã có quyền xem minh chứng và xem tệp theo đối tượng (không cần vai trò hệ thống); các thao tác ghi vẫn theo vai trò PĐT/Giáo vụ.
- Ô "⚠" là đang chờ BA trả lời câu hỏi 6. Không đổi code cho đến khi BA chốt.
- Kiểm thử: quyền xem minh chứng được kiểm trong `MoPhienTests.E06_minh_chung_IDOR_chi_chinh_chu_PDT_cung_co_so_va_thanh_vien_HD` (tích hợp, cần Docker). Phần ma trận theo vai trò hệ thống (§1) vẫn do `MaTranPhanQuyenTests` kiểm.
