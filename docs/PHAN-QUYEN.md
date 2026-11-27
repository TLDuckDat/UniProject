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
| `HeThong.ChuyenVaiTro` | ✔ | | | | | | | | Toàn trường; chỉ khi `QuanTri:ChoPhepChuyenVaiTro = true` | Kiểm thử: Quản trị đóng vai tài khoản khác (mục 1d) |
| `RuleSet.QuanLy` | ✔ | | | | | | | | Toàn trường | UC-1 Quản lý RuleSet theo khóa |
| `DanhMuc.QuanLy` | ✔ | | | | | | | | Toàn trường | UC-1 (danh mục cơ sở/khoa/bộ môn – mục Actor) · Phần 11 P5: danh mục phòng bảo vệ |
| `AuditLog.Xem` | ✔ | ✔⚠ | | | | | | | QuanTri: toàn trường · PĐT: cơ sở | UC-5 Sửa điểm sau chốt (bắt buộc log) |
| `Dot.QuanLy` | | ✔ | | | | | | | Cơ sở | UC-1 Mở đợt, cấu hình mốc & tham số |
| `XetDieuKien.Chay` | | ✔ | | | | | | | Cơ sở | UC-1 Xét điều kiện giao · UC-4 Xét bảo vệ K1–K6 |
| `QuyetDinh.GhiNhan` | | ✔ | | | | | | | Cơ sở | UC-1 QĐ giao · UC-4 QĐ thành lập HĐ · UC-5 QĐ sửa điểm |
| `LichHocKy.QuanLy` | | ✔ | | | | | | | Cơ sở | Quyền hẹp (23/11/2026): xem/thêm/sửa/xóa lịch học kỳ (D01 – hạn hoãn bảo vệ); có AuditLog. Endpoint `api/v1/lich-hoc-ky`; giao diện `/lich-hoc-ky`. Vai trò khác: 403 (`LichHocKyTests`) |
| `DeTai.DeXuat` | | | | | | ✔ | ✔ | | GV: bộ môn của mình · SV: bản thân | UC-2 Đề xuất đề tài / SV tự đề xuất |
| `DeTai.Duyet` | | | ✔⚠ | ✔ | | | | | TBM: bộ môn · LĐK: khoa | UC-2 Duyệt đề tài |
| `PhanCong.QuanLy` | | | ⚠ | ✔ | | | | | Bộ môn | UC-2 Phân công GVHD/GVĐD, duyệt vượt quota, đổi GVHD |
| `HoiDong.DeXuat` | | | ✔ | | | | | | Khoa (đợt: cơ sở chứa khoa) | UC-4 Đề xuất Hội đồng. Quyền hẹp (23/11/2026): vào đợt trong phạm vi, chỉ trang Hội đồng – tạo, sửa, thay thành viên khi còn nháp; không ghi nhận QĐ; đọc danh mục khoa và giảng viên – xem mục 1c |
| `LichBaoVe.Xep` | | | | | ✔ | | | | Khoa | UC-4 Xếp lịch bảo vệ (phòng, ca) |
| `LichBaoVe.Xem` | | ✔ | ✔ | | ✔ | | | | PĐT: cơ sở · LĐK: khoa · Giáo vụ: khoa | UC-4 Xem lịch bảo vệ TOÀN ĐỢT (thành viên HĐ dùng "Lịch của tôi", mục 5) |
| `LichBaoVe.QuanLy` | | | | | ✔ | | | | Đợt của cơ sở chứa khoa của Giáo vụ (lọc phạm vi) · phòng: cơ sở | Quyền HẸP (22/11/2026): Giáo vụ vào đợt (danh sách, chi tiết) CHỈ để xếp lịch bảo vệ, xem hội đồng, quản lý phòng; KHÔNG có `Dot.QuanLy` – xem mục 1b |
| `HoiDong.MoPhien` | | ✔ | | | ✔ | | | | Cơ sở | UC-4 Mở phiên, điểm danh, quorum, K1 tại ngày bảo vệ (E02, E12), ghi vắng (E06, E07) |
| `Diem.Chot` | | ✔ | | | | | | | Cơ sở | UC-5 Chốt điểm ĐATN |
| `Diem.SuaSauChot` | | ✔ | | | | | | | Cơ sở (bắt buộc số QĐ + log) | UC-5 Sửa điểm sau khi chốt |
| `SinhVien.Xem` | ✔⚠ | ✔ | ✔ | ✔⚠ | ✔⚠ | ✔⚠ | | | Theo phạm vi vai trò (cơ sở / khoa / bộ môn) | UC-1…UC-4 tra cứu SV |
| `BaoCao.Xem` | | ✔ | ✔ | | ⚠ | | | | PĐT: cơ sở · LĐK: khoa | Actor: Lãnh đạo Khoa xem báo cáo |
| `HoSo.CuaToi` | | | | | | | ✔ | | Bản thân | UC-1…UC-5 phía SV (xem kết quả, nộp, gửi đơn) |
| `ThuVien.TiepNhan` | | | | | | | | ✔ | Cơ sở | UC-5 Tiếp nhận, lưu trữ bản cuối |
| `DonTu.XuLy` | | ✔ | | ✔ | | ✔ | | | PĐT: cơ sở · TBM: bộ môn · GV: hồ sơ mình là GVHD (theo bước) | P2.1b Hộp đơn chờ xử lý và duyệt đơn theo từng bước |

## 1b. Giáo vụ trong đợt – quyền hẹp `LichBaoVe.QuanLy` (22/11/2026)

Yêu cầu người phụ trách: Giáo vụ xếp lịch từ giao diện nhưng KHÔNG được cấp `Dot.QuanLy`. Quyền mới `LichBaoVe.QuanLy` chỉ gán cho Giáo vụ.

| Thao tác của đợt | Endpoint | Quyền | Giáo vụ |
|---|---|---|---|
| Danh sách, chi tiết đợt | `GET dot-datn`, `GET dot-datn/{id}` | `Dot.QuanLy` hoặc `LichBaoVe.QuanLy` | ✔ (chỉ đợt trong phạm vi; đợt cơ sở khác: không thấy / lỗi) |
| Danh sách hội đồng của đợt | `GET dot-datn/{id}/hoi-dong` | `HoiDong.DeXuat`, `Dot.QuanLy`, `QuyetDinh.GhiNhan` hoặc `LichBaoVe.QuanLy` | ✔ (chỉ xem; đề xuất/sửa HĐ vẫn là Lãnh đạo Khoa) |
| SV chờ xếp lịch (mã, họ tên của hồ sơ DUOC_BAO_VE) | `GET dot-datn/{id}/lich-bao-ve/sinh-vien-cho-xep` (mới) | `LichBaoVe.Xep`, `LichBaoVe.QuanLy` hoặc `Dot.QuanLy` | ✔ |
| Lịch, ca, gợi ý, lưu, dời lịch | `…/lich-bao-ve…`, `…/ca-bao-ve` | như cũ (`LichBaoVe.Xem` / `LichBaoVe.Xep`) | ✔ |
| Phòng bảo vệ (xem, thêm, sửa) | `phong-bao-ve` | `DanhMuc.QuanLy` hoặc `LichBaoVe.QuanLy` | ✔ chỉ cơ sở trong phạm vi |
| Mọi thao tác khác của đợt: hồ sơ SV, thêm SV, sửa/đóng/tạo đợt, xét giao, xét bảo vệ, khiếu nại, QĐ giao, đề xuất HĐ, làm lại, xét tốt nghiệp | `dot-datn/{id}/…` | `Dot.QuanLy` / `XetDieuKien.Chay` / `QuyetDinh.GhiNhan` / `HoiDong.DeXuat` | ✘ **403** |

Giao diện: module `/dot-datn` cho vào với `LichBaoVe.QuanLy`; từng trang con có guard riêng – Giáo vụ vào được danh sách, chi tiết đợt, Hội đồng, Xếp lịch, Phòng (`/dot-datn/{id}/phong`) và Phiên bảo vệ (mở phiên – quyền `HoiDong.MoPhien` có sẵn); các trang khác (xét bảo vệ, chấm điểm, làm lại, xét tốt nghiệp, thống kê) chuyển `/403`. Chi tiết đợt ẩn tab Sinh viên, Quyết định giao, Khiếu nại và các nút ngoài phạm vi. Màn xếp lịch lấy SV chờ xếp từ endpoint mới thay cho danh sách hồ sơ của đợt.

Test: `GiaoVuLichBaoVeQuanLyTests` (vào được; 14 thao tác khác của đợt bị 403; đợt và phòng cơ sở khác bị chặn; vai trò không có quyền vẫn 403), E2E `web/e2e/giao-vu-xep-lich.e2e.ts`.

## 1c. Lãnh đạo Khoa đề xuất Hội đồng – quyền hẹp `HoiDong.DeXuat` (23/11/2026)

Không cấp `Dot.QuanLy` hay `LichBaoVe.QuanLy` cho Lãnh đạo Khoa. Quyền `HoiDong.DeXuat` (đã có) mở thêm:

| Thao tác | Endpoint | Quyền | Lãnh đạo Khoa |
|---|---|---|---|
| Danh sách, chi tiết đợt | `GET dot-datn`, `GET dot-datn/{id}` | `Dot.QuanLy`, `LichBaoVe.QuanLy` hoặc `HoiDong.DeXuat` | ✔ đợt của cơ sở chứa khoa; cơ sở khác: không thấy / lỗi |
| Danh sách Hội đồng của đợt | `GET dot-datn/{id}/hoi-dong` | như cũ (có `HoiDong.DeXuat`) | ✔ chỉ HĐ của khoa mình (lọc phạm vi khoa) |
| Tạo đề xuất HĐ (nháp) | `POST dot-datn/{id}/hoi-dong` | `HoiDong.DeXuat` | ✔ |
| Sửa đề xuất nháp (mã, tên) | `PUT hoi-dong/{id}` (mới) | `HoiDong.DeXuat` | ✔ chỉ khi Nhap; đã có QĐ → `UPM_HOI_DONG_DA_CO_QUYET_DINH` (422) |
| Thay thành viên, cấu hình trực tuyến khi nháp | `POST hoi-dong/{id}/thay-thanh-vien`, `PUT …/truc-tuyen` | như cũ | ✔ khi Nhap (sau QĐ: chỉ PĐT) |
| Đọc danh mục khoa, giảng viên | `GET danh-muc/khoa`, `GET danh-muc/giang-vien` | `DanhMuc.QuanLy` hoặc `HoiDong.DeXuat` (loại khác: chỉ `DanhMuc.QuanLy`) | ✔ lọc phạm vi; `danh-muc/coso`, `phong-bao-ve`… 403 |
| Ghi nhận QĐ thành lập (duyệt) | `POST hoi-dong/{id}/quyet-dinh` | `QuyetDinh.GhiNhan` | ✘ 403 |
| Mọi thao tác khác của đợt, lịch bảo vệ, phòng, lịch học kỳ | | | ✘ 403 |

Giao diện: module `/dot-datn` cho vào với `HoiDong.DeXuat`; route con chỉ danh sách, chi tiết và `/dot-datn/{id}/hoi-dong`; xếp lịch, phòng, phiên và các trang khác → `/403`. Chi tiết đợt chỉ có lối «Hội đồng bảo vệ». Trang Hội đồng: «Đề xuất Hội đồng», «Sửa đề xuất» và «Thay thành viên» khi còn nháp; sau QĐ, «Thay thành viên» chỉ hiện cho PĐT (trước đây hiện cho LĐK dù API trả 403).

Test: `LanhDaoKhoaHoiDongTests` (vào được + tạo/sửa nháp + không duyệt + không sửa sau QĐ; 15 thao tác bị 403; cơ sở khác bị chặn), `dot-datn.routes.spec.ts`, E2E `web/e2e/lanh-dao-khoa-hoi-dong.e2e.ts`.

## 1d. Quản trị chuyển vai trò để kiểm thử – `HeThong.ChuyenVaiTro` (23/11/2026)

Quản trị đóng vai một tài khoản khác để kiểm tra chức năng theo đúng quyền của tài khoản đó, rồi quay về Quản trị. **Tắt mặc định ở production** (`QuanTri:ChoPhepChuyenVaiTro = false` trong `appsettings.json`; bật trong Development).

| Thao tác | Endpoint | Quyền | Ghi chú |
|---|---|---|---|
| Xem chức năng có bật | `GET auth/chuyen-vai-tro/trang-thai` | `HeThong.ChuyenVaiTro` | |
| Tìm tài khoản để đóng vai | `GET auth/chuyen-vai-tro/ung-vien?vaiTro=&q=` | `HeThong.ChuyenVaiTro` | Không gồm Quản trị, tài khoản khóa, chính mình; tối đa 50 |
| Bắt đầu đóng vai | `POST auth/chuyen-vai-tro` | `HeThong.ChuyenVaiTro` | Trả access token ngắn hạn của tài khoản đích, claim `chuyen_tu` = id Quản trị; **không** cấp refresh token (cookie phiên Quản trị giữ nguyên). Đang đóng vai thì không đóng vai tiếp (403 vì token đích không có quyền) |
| Kết thúc | `POST auth/chuyen-vai-tro/ket-thuc` | chỉ cần đăng nhập | Ghi audit khi token có `chuyen_tu`; token thường: không làm gì |

Lỗi: `UPM_CHUYEN_VAI_TRO_TAT`, `UPM_CHUYEN_VAI_TRO_CHINH_MINH`, `UPM_CHUYEN_VAI_TRO_QUAN_TRI`, `UPM_CHUYEN_VAI_TRO_TAI_KHOAN_KHOA`, `UPM_TAI_KHOAN_NOT_FOUND`. AuditLog `LoaiDoiTuong = ChuyenVaiTro`: bắt đầu (Insert) và kết thúc (Delete), ghi id Quản trị và tài khoản đích.

Giao diện: `/quan-tri/chuyen-vai-tro` (tab «Chuyển vai trò») và nút «Đổi vai» / Ctrl+K trên thanh đầu trang (27/11/2026; chỉ hiện khi có quyền này và cờ bật, hoặc khi đang đóng vai). Khi đóng vai: dải cảnh báo cố định đầu trang + «Đổi vai khác», «Quay về Quản trị» (và trong menu người dùng). Đổi thẳng sang vai khác: FE kết thúc vai cũ rồi mới bắt đầu vai mới (máy chủ vẫn chặn đóng vai lồng). Tra danh sách khi đang đóng vai: FE gửi bằng token Quản trị gốc. Token đóng vai chỉ ở bộ nhớ; mã tài khoản đang đóng vai lưu ở sessionStorage nên tải lại trang hay token hết hạn thì FE đóng vai lại (đóng tab hoặc «Quay về Quản trị» là hết).

Test: `ChuyenVaiTroTests` (đóng vai Giáo vụ có đúng quyền, quyền Quản trị bị 403, không đóng vai lồng; quay về Quản trị + audit; chính mình 422; PĐT/Giáo vụ/SV 403; cờ tắt), `chuyen-vai-tro.page.spec.ts`, `auth.service.dong-vai.spec.ts`, `doi-vai-dialog.spec.ts`, E2E `doi-vai.e2e.ts` (PĐT không thấy nút, Ctrl+K không mở).

## 2. Các ô ⚠ – câu hỏi cho BA

1. **Bảng vai trò → quyền**: Giáo vụ có xem báo cáo (`BaoCao.Xem`) không? Lãnh đạo Khoa có được phân công GVHD
   (`PhanCong.QuanLy`) hay chỉ duyệt đề tài (`DeTai.Duyet` – đang cấp tạm)? GV thường có xem danh sách SV cả khoa
   (`SinhVien.Xem` – đang cấp tạm theo phạm vi khoa) hay chỉ SV mình hướng dẫn/đọc duyệt?
2. **Đăng nhập**: trường có SSO (CAS/LDAP/Microsoft 365) cần tích hợp không? Chính sách mật khẩu, khóa tài khoản?
3. **Đã trả lời (BA, Phần 15.2)**: Trưởng Bộ môn chỉ xử lý hồ sơ có đề tài thuộc bộ môn của mình; hồ sơ chưa có đề tài thì theo khoa của SV.
   Áp dụng trong `ScopeFilter` (cho `SVTrongDot`) và mọi chỗ lọc BM: phân công, đạo văn (nhập tay/cấu hình), bản bảo vệ, đơn tiến độ, đơn điều chỉnh.
   Phân công: đề tài gắn vào hồ sơ phải thuộc bộ môn của người phân công (B05).

Ngoài ra: Quản trị có cần xem dữ liệu SV (`SinhVien.Xem` ✔⚠) hay chỉ quản trị hệ thống? Phòng ĐT có xem toàn bộ
AuditLog của cơ sở (`AuditLog.Xem` ✔⚠)?

## 3. Quyền theo vai trò trên từng SV (không nằm trong ma trận)

Kiểm qua `IQuyenTrenSV` trên từng hồ sơ `SVTrongDot`, KHÔNG phụ thuộc vai trò hệ thống:

| Kiểm tra | Nguồn dữ liệu | Dùng cho |
|---|---|---|
| `LaGVHD` | `PhanCong` (VaiTro = GVHD, còn hiệu lực) | Chấm tiến độ, điểm GVHD, đồng ý/không đồng ý bảo vệ (UC-3) |
| `LaGVDD` | `PhanCong` (VaiTro = GVDD, còn hiệu lực) | Đọc duyệt, điểm GVĐD, yêu cầu sửa gấp (UC-3) |
| `LaThanhVienHoiDong` | `LichBaoVe` + `ThanhVienHoiDong` | Chấm phiếu điểm, biên bản, mở/chốt phiên (UC-4) |

**Giao diện «Hội đồng & bảo vệ» (`/hoi-dong`, 27/11/2026).** Thành viên Hội đồng là vai trò trên từng Hội đồng, không phải quyền, nên route mở bằng `data.hoacVaiTro: ['GiangVien']` (menu và `roleGuard` đều xét: có MỘT vai trò này thì vào dù thiếu `quyen`) – không cấp thêm quyền rộng cho vai trò GiangVien. Vai trò quản lý vào bằng quyền hẹp sẵn có (`HoiDong.DeXuat`, `LichBaoVe.Xep`, `LichBaoVe.QuanLy`) và chỉ thấy khu «Quản lý Hội đồng theo đợt» (lối vào trang của đợt, mỗi lối ẩn theo quyền của route con). Thao tác trên buổi bảo vệ hiện theo chức danh và trạng thái Hội đồng (chấm phiếu: có mặt + đang mở phiên; nhập hộ: Thư ký; lập biên bản: Thư ký; xác nhận: Chủ tịch); server kiểm lại từng thao tác. Sinh viên, Thư viện, PĐT (không là giảng viên): không có mục menu, mở thẳng `/hoi-dong` → `/403` (E2E `hoi-dong.e2e.ts`).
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

- **Danh mục đề tài** (`GET api/v1/de-tai?dotId=`): SV chỉ thấy đề tài ĐÃ DUYỆT của đợt SV đang có hồ sơ (BA 15.2); người khác theo phạm vi dữ liệu.
- **Phiếu và báo cáo tiến độ**: SV chính chủ, GVHD còn hiệu lực, PĐT trong cơ sở, Trưởng BM trong phạm vi bộ môn (mục 2, câu 3). GVĐD và đồng HD không xem.
- **Quyển (phiên bản)**: SV chính chủ, GVHD và GVĐD còn hiệu lực, PĐT trong cơ sở, Trưởng BM trong phạm vi bộ môn (mục 2, câu 3). Đồng HD không đọc quyển.
- **Đồng hướng dẫn**: chỉ nhận xét báo cáo tiến độ, ghi vào cột `DongHDNhanXet` (không ghi đè nhận xét GVHD). Không chấm điểm.
- **Tệp đính kèm** (`GET api/v1/tep/{id}`, `GET api/v1/quyen/{id}/tai`): kiểm theo đối tượng sở hữu qua `ITruyCapTepService`. Báo cáo: thêm đồng HD để nhận xét. Biên bản và quyết định: chỉ PĐT hoặc Trưởng BM trong cơ sở. Tệp không gắn đối tượng nào → 422 `UPM_TEP_NOT_FOUND`.

⚠ Câu hỏi cho BA (bổ sung mục 2):
4. GVĐD có cần xem phiếu giao nhiệm vụ không? Hiện không.
5. Đồng hướng dẫn có cần đọc quyển để góp ý không? Hiện không; góp ý chỉ qua nhận xét báo cáo tiến độ.
6. ~~(Phần 11) Mở phiên~~ – ĐÃ TRẢ LỜI (BA): Chủ tịch và Thư ký của HĐ được mở phiên của CHÍNH HĐ đó; PĐT và Giáo vụ vẫn được; Ủy viên thì không.
7. ~~(Phần 11) Xem lịch~~ – ĐÃ TRẢ LỜI (BA): thành viên HĐ xem đầy đủ lịch của các HĐ mình là thành viên còn hiệu lực ("Lịch của tôi"). Lịch toàn đợt chỉ PĐT, Lãnh đạo Khoa, Giáo vụ.

## 5. Phần 11 – thành viên Hội đồng trên từng lịch bảo vệ

Kiểm theo `ITruyCapTepService` (`KiemTraQuyenLichBaoVeAsync`), `HoiDongService`/`MoPhienService` (mở phiên) và `LichBaoVeService` (lịch). Thành viên HĐ là thành viên **còn hiệu lực** của Hội đồng (không bị thay thế theo E04). Ký hiệu như §4.

| Thao tác (Phần 11) | SV chính chủ | SV khác | Chủ tịch (HĐ đó) | Thư ký (HĐ đó) | Ủy viên (HĐ đó) | GV ngoài HĐ | PĐT cùng cơ sở | PĐT khác cơ sở | Giáo vụ | LĐK cùng khoa |
|---|---|---|---|---|---|---|---|---|---|---|
| Mở phiên (`POST api/v1/hoi-dong/{id}/mo-phien`) | — | — | ✔ | ✔ | ✘ | ✘ | ✔ | ✘ | ✔ | ✘ |
| Ghi vắng E06/E07 (`POST api/v1/lich-bao-ve/{id}/vang`) | — | — | ✘ | ✘ | ✘ | ✘ | ✔ | ✘ | ✔ | ✘ |
| SV nộp minh chứng + lý do (`POST api/v1/lich-bao-ve/{id}/minh-chung`, multipart) | ✔ | ✘ | ✘ | ✘ | ✘ | ✘ | ✘ | ✘ | ✘ | ✘ |
| PĐT duyệt minh chứng (`POST api/v1/lich-bao-ve/{id}/duyet-minh-chung`): đồng ý → T16, từ chối → E07 | — | — | ✘ | ✘ | ✘ | ✘ | ✔ | ✘ | ✔ | ✘ |
| Xem minh chứng vắng (`GET api/v1/lich-bao-ve/{id}/minh-chung`, `GET api/v1/tep/{id}`) | ✔ | ✘ | ✔ | ✔ | ✔ | ✘ | ✔ | ✘ | ✘ | ✘ |
| Xem lịch toàn đợt (`GET api/v1/dot-datn/{id}/lich-bao-ve`, quyền `LichBaoVe.Xem`) | — | — | ✘ | ✘ | ✘ | ✘ | ✔ | ✘ | ✔ | ✔ |
| "Lịch của tôi" (`GET api/v1/lich-bao-ve/cua-toi`) – đầy đủ lịch các HĐ còn hiệu lực của mình | — | — | ✔ (HĐ mình) | ✔ (HĐ mình) | ✔ (HĐ mình) | ✘ (không thấy HĐ khác) | — | — | — | — |
| "Hội đồng của tôi" (`GET api/v1/hoi-dong/cua-toi`, 27/11/2026) – HĐ còn hiệu lực của mình + chức danh, thành viên; thành viên bị thay (E04) không thấy nữa | — | — | ✔ (HĐ mình) | ✔ (HĐ mình) | ✔ (HĐ mình) | ✘ (rỗng nếu không thuộc HĐ nào) | rỗng | rỗng | rỗng | rỗng (trừ khi là thành viên) |
| Chấm phiếu điểm, biên bản (Phần 12): xem mục 6 | — | — | ✔ (HĐ mình) | ✔ (HĐ mình) | ✔ (HĐ mình) | ✘ | — | — | — | — |

Ghi chú:
- "✘" với PĐT/Giáo vụ ở cột "Mở phiên", "Ghi vắng" do quyền vai trò; PĐT khác cơ sở bị chặn bởi phạm vi cơ sở.
- Mở phiên: Chủ tịch/Thư ký được mở chỉ khi còn hiệu lực trong đúng HĐ đó. Ủy viên hoặc người thuộc HĐ khác bị `UPM_PERMISSION_DENIED`.
- Ghi vắng vẫn chỉ PĐT/Giáo vụ (BA không yêu cầu thay đổi).
- Minh chứng do SV nộp: `NgayNopMinhChung` = ngày nộp thực tế; nộp sau hạn `RuleSet.SoNgayNopMinhChungVang` ngày làm việc bị từ chối. Lịch vẫn DuKien đến khi PĐT duyệt. Tệp phải do chính SV tải lên (`NguoiTaoId`), PĐT duyệt kiểm lại (`UPM_TEP_KHONG_DUNG_NGUOI_NOP`).
- Xem minh chứng: theo đối tượng, không phụ thuộc vai trò hệ thống. Thành viên HĐ đọc được; tệp của lịch khác bị 403.
- Kiểm thử tích hợp: `BaoVe/MoPhienTests` (`Mo_phien_Chu_tich_…`, `Mo_phien_Thu_ky_…`, `Lich_toan_dot_…`, `Lich_cua_toi_…`, `E06_minh_chung_IDOR_…`).

## 6. Phần 12–14 – chấm điểm, chốt, đơn, thống kê

Các thao tác dưới đây kiểm quyền theo hai cách: mã quyền (`BangQuyen`) khi có mã riêng, hoặc theo tư cách trong Hội đồng / chính chủ kiểm trong service (chưa có mã quyền riêng; xem Quyết định tạm trong PROGRESS).

- **Phiếu điểm** (`GET|PUT api/v1/lich-bao-ve/{id}/phieu/cua-toi`, `POST …/nop`): chỉ thành viên CÓ MẶT của Hội đồng đang mở phiên, buổi còn DuKien. Có mặt được ghi nhận khi mở phiên; GVHD ngồi Hội đồng vẫn được chấm độc lập. **PĐT không nhập phiếu** (chỉ mở phiên và chốt; PĐT không phải thành viên thì bị chặn `UPM_CHI_THANH_VIEN_HOI_DONG`). Thư ký nhập hộ (`…/nhap-ho`) cho thành viên có mặt chưa nộp, đánh cờ nhập hộ.
- **Cờ E09 "SV không giải trình được số liệu"** (`SVKhongGiaiTrinhDuoc` trên phiếu): thành viên đánh cờ khi nhập phiếu; nhận xét bắt buộc khi nộp nếu điểm dưới ngưỡng đạt (5,5, RuleSet) hoặc có cờ; còn lại nhận xét tùy chọn. Không trả phiếu của người khác (chưa có phiếu của mình → 204). Nộp rồi thì khóa.
- **Tình trạng nộp phiếu** (`GET …/phieu/tinh-trang`): thành viên Hội đồng; chỉ trả số đếm, không lộ điểm.
- **Thư ký nhập hộ** (`PUT …/phieu/{thanhVienId}/nhap-ho`): Thư ký của Hội đồng; chỉ cho thành viên có mặt chưa nộp (E11).
- **Biên bản** (`GET|PUT api/v1/lich-bao-ve/{id}/bien-ban`): lập là Thư ký; xem là thành viên Hội đồng của buổi.
- **Chủ tịch xác nhận chênh lệch** (`POST …/bien-ban/xac-nhan`): Chủ tịch của Hội đồng (E10).
- **Chốt điểm Hội đồng** (`POST api/v1/hoi-dong/{id}/chot-diem`): mã quyền `Diem.Chot` (PĐT).
- **Tạo bù điểm 0 cho SV vắng không lý do** (`POST api/v1/dot-datn/{id}/diem/tao-bu-e07`): mã quyền `Diem.Chot`.
- **Sửa điểm sau chốt** (`POST api/v1/dot-datn/{id}/diem/{svTrongDotId}/sua-sau-chot`): mã quyền `Diem.SuaSauChot`; bắt buộc số quyết định và lý do.
- **Phúc khảo** (`POST api/v1/diem/{svTrongDotId}/phuc-khao`): SV chính chủ hồ sơ; chỉ tạo đơn chờ xử lý.
- **Danh sách đủ điều kiện đẩy xét tốt nghiệp** (`GET api/v1/dot-datn/{id}/xet-tot-nghiep`): mã quyền `Dot.QuanLy`; phạm vi đợt qua `IScopeFilter` (ngoài phạm vi 422 `UPM_DOT_NOT_FOUND`).
- **Xuất danh sách đẩy xét (Excel)** (`GET api/v1/dot-datn/{id}/xet-tot-nghiep/xlsx`, 13.2): mã quyền `Dot.QuanLy`; cùng nguồn với danh sách trên. **Chỉ xuất, không đổi trạng thái hồ sơ** (quyết định tạm, chờ BA xác nhận thao tác «đẩy xét»).
- **Đẩy xét tốt nghiệp theo lượt** (P2.1a): `POST api/v1/dot-datn/{id}/xet-tot-nghiep/day-xet` (chỉ SV đủ điều kiện trong đợt; SV đã đẩy cần `xacNhanDayLai=true`, nếu không 422 `UPM_DAY_XET_DA_DAY`); `GET .../xet-tot-nghiep/luot` (danh sách lượt); `GET .../xet-tot-nghiep/luot/{luotId}/xlsx`. Mã quyền `Dot.QuanLy`; lượt thuộc đợt ngoài phạm vi 422 `UPM_DAY_XET_LUOT_NOT_FOUND`. Đẩy xét KHÔNG đổi trạng thái hồ sơ (quyết định BA P2.1a).
- **Báo cáo Excel theo đợt** (`GET api/v1/dot-datn/{id}/bao-cao/{xet-giao|phan-cong|lich-bao-ve|hoan-lam-lai}/xlsx`, 14.3): mã quyền `Dot.QuanLy`; phạm vi cơ sở qua `IScopeFilter`; ngoài phạm vi 422 `UPM_DOT_NOT_FOUND`. Chỉ đọc.
- **Hồ sơ liêm chính** (`api/v1/liem-chinh`, 13.6): mã quyền `Dot.QuanLy` cho danh sách, chi tiết (kèm phiên bản quyển theo băm), ghi nhận, kết luận (một lần), đính kèm. Phạm vi cơ sở qua `IScopeFilter` (`ScopeFilter`: HoSoLiemChinh → SVTrongDot); ngoài phạm vi 422 `UPM_LIEM_CHINH_NOT_FOUND`. Đã kết luận: 422 `UPM_LIEM_CHINH_DA_KET_LUAN`. Hậu kiểm G06 `POST api/v1/svtrongdot/{id}/mo-hau-kiem`: mã quyền `Dot.QuanLy`, chỉ khi hồ sơ HOAN_TAT (422 `UPM_LIEM_CHINH_CHUA_TOT_NGHIEP`). Hồ sơ mở TỰ ĐỘNG khi PĐT/Trưởng BM ghi kết quả đạo văn vượt ngưỡng (không có endpoint mở tay).
- **Quyết định (quản lý tập trung)** (`api/v1/quyet-dinh`, 13.5, P2.1c): mã quyền `Dot.QuanLy`; phạm vi cơ sở qua `IScopeFilter` (ngoài phạm vi 422 `UPM_QD_NOT_FOUND`). Danh sách `GET`, chi tiết `GET {id}`, tạo nháp `POST`, sửa nháp `PUT {id}` (đã ban hành: 422 `UPM_QD_DA_BAN_HANH`), gắn hoặc thay bản scan `PUT {id}/file-scan` (chỉ khi còn nháp), ban hành `POST {id}/ban-hanh` (cần số và bản scan, thiếu: 422 `UPM_QD_CHUA_DU_DE_BAN_HANH`; đặt khóa dữ liệu), điều chỉnh `POST {id}/dieu-chinh` (chỉ cho quyết định đã ban hành, 422 `UPM_QD_GOC_CHUA_BAN_HANH`; tạo nháp loại DieuChinh liên kết tới gốc). Số trùng trong cơ sở: 422 `UPM_QD_TRUNG_SO`.
- **Gắn/bỏ đối tượng quyết định** (`POST api/v1/quyet-dinh/{id}/doi-tuong`, `DELETE api/v1/quyet-dinh/{id}/doi-tuong/{doiTuongId}`, 13.5/P2.4): mã quyền `Dot.QuanLy`; chỉ khi còn là nháp (đã ban hành: 422 `UPM_QD_DA_BAN_HANH`); đúng một đối tượng mỗi lần (422 `UPM_QD_DOI_TUONG_KHONG_HOP_LE`); đối tượng phải thuộc cơ sở của quyết định (422 `UPM_QD_DOI_TUONG_NOT_FOUND`); trùng: 422 `UPM_QD_DOI_TUONG_DA_GAN`. Chi tiết `GET quyet-dinh/{id}` có danh sách đối tượng và các quyết định điều chỉnh.
- **Hồ sơ của tôi – dòng thời gian (13.8)** (`GET api/v1/ho-so-cua-toi/{svTrongDotId}/dong-thoi-gian`): mã quyền `HoSo.CuaToi` (chỉ SV); chỉ đọc; chỉ hồ sơ của chính SV, hồ sơ khác 422 `UPM_HO_SO_CUA_TOI_NOT_FOUND`; gồm chuyển trạng thái (`LichSuTrangThai`), đơn từ (gửi và xử lý, `DonTu`) và nộp quyển (`PhienBanQuyen`), sắp theo thời điểm.
- **Tạo đơn khung tổng quát** (`POST api/v1/svtrongdot/{id}/don-tu`, 13.4): SV chính chủ (`HoSo.CuaToi`); loại phải có dòng `CauHinhLuongDon` (hiện: TamDung). Đã có đơn cùng loại đang chờ → 422 `UPM_DON_DANG_CHO_XU_LY`.
- **Hộp đơn chờ xử lý** (`GET api/v1/don-tu/cho-xu-ly`, 13.4): mã quyền `DonTu.XuLy` (PĐT, Trưởng BM, giảng viên; SV không có); chỉ liệt kê đơn đang ở bước mà vai trò và phạm vi của người dùng khớp (P2.1b) loại mà vai trò người dùng được duyệt theo cấu hình, trong phạm vi cơ sở (PĐT).
- **Xử lý đơn** (`POST api/v1/don-tu/{id}/xu-ly`, 13.4, P2.1b/P2.3): mã quyền `DonTu.XuLy`; kiểm vai trò và phạm vi của bước hiện tại; đồng ý ở bước giữa chuyển bước kế tiếp (đơn vẫn chờ), bước cuối mới DaDuyet; từ chối bắt buộc lý do. Đồng ý ở bước cuối áp hiệu lực theo loại: gia hạn C05 (cần `hanMoi`, sau hạn mốc chưa nộp), xin dừng C04 (RUT, T06), tạm dừng C03 (T05). Lỗi ở hiệu lực làm hủy cả giao dịch.
- **Đăng ký làm lại** (`POST api/v1/svtrongdot/{id}/dang-ky-lam-lai`): SV chính chủ; hồ sơ đang PHAI_LAM_LAI hoặc KHONG_DU_DK.
- **Thống kê đợt** (`GET api/v1/dot-datn/{id}/thong-ke`): mã quyền `Dot.QuanLy`, phạm vi theo quyền.
- **Bản cuối sau bảo vệ (13.1)**: SV chính chủ nộp PDF `POST api/v1/svtrongdot/{id}/ban-cuoi` (hồ sơ DAT hoặc CHO_BAN_CUOI, trong hạn `SoNgayNopBanCuoi`, mặc định 14 ngày lịch sau buổi bảo vệ); GVHD còn hiệu lực xác nhận `POST api/v1/svtrongdot/phien-ban/{id}/ban-cuoi/gvhd` (đồng ý, hoặc yêu cầu nộp lại kèm nhận xét); Thư viện (`ThuVienTiepNhan`) tiếp nhận `POST …/phien-ban/{id}/ban-cuoi/tiep-nhan` khi GVHD đã đồng ý → LuuTruThuVien (MaLuuTru) và T22 HOAN_TAT. PĐT không tiếp nhận bản cuối.
- **Giới hạn tải tệp (15.4)** (`GET api/v1/tep/gioi-han`): mọi tài khoản đã đăng nhập (không cần mã quyền riêng); chỉ đọc cấu hình `Files:GioiHanToiDaMB`, `GioiHanQuyenMB`, `GioiHanTaiLieuKhacMB` để giao diện kiểm dung lượng trước khi tải. Quyển ĐATN (nộp quyển, bản cuối) vượt giới hạn quyển 422 `UPM_QUYEN_QUA_GIOI_HAN`; mọi tệp khác (tải tệp chung, minh chứng vắng, báo cáo tiến độ, đính kèm quyển, import CSV) vượt giới hạn tệp khác 422 `UPM_TEP_QUA_GIOI_HAN`; vượt giới hạn truyền tải 413 `UPM_TEP_VUOT_TRAN_GIOI_HAN`. Quyền tải tệp không đổi.
- **Bản cuối chờ GVHD xác nhận (luồng bản cuối trên giao diện)**: `GET api/v1/svtrongdot/ban-cuoi/cho-gvhd?dotId=`, không cần mã quyền riêng; chỉ trả bản cuối của hồ sơ mà GV là GVHD còn hiệu lực, hồ sơ CHO_BAN_CUOI, GVHD chưa quyết định và chưa lưu trữ; chỉ phiên bản mới nhất của mỗi SV. Quyết định qua `POST …/phien-ban/{id}/ban-cuoi/gvhd` (đã có). Màn hình: «Hướng dẫn & đọc duyệt» của trang Quyển.
- **Hàng đợi tiếp nhận bản cuối (13.8)**: `GET api/v1/svtrongdot/ban-cuoi/cho-tiep-nhan`, mã quyền `ThuVien.TiepNhan`; chỉ phiên bản mới nhất của mỗi SV và bản chưa có LuuTruThuVien; chỉ bản cuối chưa có LuuTruThuVien, thuộc cơ sở của tài khoản Thư viện; mỗi dòng có cờ `gvhdDongY` để giao diện khóa nút tiếp nhận khi GVHD chưa đồng ý. Thao tác tiếp nhận dùng endpoint ở trên.
- **Bảng điểm đợt (Excel)** (`GET api/v1/dot-datn/{id}/bang-diem/xlsx`, 12.8): mã quyền `Dot.QuanLy`; đợt và hồ sơ theo phạm vi cơ sở (IScopeFilter); ngoài phạm vi 422 `UPM_DOT_NOT_FOUND`. Giảng viên không xuất được (403).
- **Nhắc hạn bản cuối** (job nhắc việc Phần 9, `LoaiNhac.HanBanCuoi`): gửi cho SV, không gửi BM; mỗi hạn một lần (`LichNhacViec`).
- **PDF biên bản** (`GET api/v1/lich-bao-ve/{id}/bien-ban/pdf`): thành viên Hội đồng còn hiệu lực của buổi (`LayBuoiVaThanhVienAsync`); chưa lập biên bản thì `UPM_BIEN_BAN_CHUA_LAP`.

Kiểm thử tích hợp: `BaoVe/ChamDiemTests`, `BaoVe/BienBanTests`, `BaoVe/ChotDiemTests`, `BaoVe/ChotDiemRuleTests`, `BaoVe/SuaDiemSauChotTests`, `BaoVe/PhucKhaoTests`, `BaoVe/DiemE07Tests`, `BaoVe/XetTotNghiepTests`, `BaoVe/LamLaiTests`, `BaoVe/ThongKeTests`.
