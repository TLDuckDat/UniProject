# Thiết kế chi tiết – Hệ thống Quản lý ĐATN UTC/UTC2

> Trích tự động từ `DATN-UTC-thiet-ke.drawio` (bản 1.2). Đây là nguồn chuẩn cho tên bảng/cột khi code. Phần nghiệp vụ đầy đủ xem `dac-ta-nghiep-vu.html`.

## 1. ERD – Bảng, cột, quan hệ

Quy ước: PK = khóa chính, FK = khóa ngoại, UK = unique. Kiểu dữ liệu theo SQL Server. ⚠Oxx = câu hỏi còn mở (xem mục 4).

**Cột audit (quyết định BA, bổ sung Phần 3b – không liệt kê lại trong từng bảng):** mọi bảng nghiệp vụ có thêm
`NgayTao datetime2` (UTC), `NguoiTaoId bigint null` (FK TaiKhoan), `NgaySua datetime2 null`, `NguoiSuaId bigint null` (FK TaiKhoan),
do hệ thống tự điền (job hệ thống: người = NULL). NGOẠI TRỪ: AuditLog, LichSuTrangThai, RefreshToken và các bảng đồng bộ đã có
`DongBoLuc` (BangDiem, KyLuatSV, ThongTinTienDoSV).

**CoSoId (quyết định BA):** chỉ bảng gốc có `CoSoId` (DotDATN, SVTrongDot, HoiDong, QuyetDinh, GiangVien, SinhVien, Khoa, PhongBaoVe);
bảng con lọc theo cơ sở qua bảng gốc (vd PhieuDiem → LichBaoVe → HoiDong.CoSoId).

### ERD-01 · Tổ chức & nhân sự

#### `CoSo`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| UK | MaCoSo | nvarchar(10) |
|  | TenCoSo | nvarchar(100) |
|  | ConHoatDong | bit |

#### `Khoa`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | CoSoId | bigint |
|  | MaKhoa | nvarchar(20) |
|  | TenKhoa | nvarchar(150) |
|  | KhoiNganh | enum(KyThuat,KinhTe) |

#### `BoMon`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | KhoaId | bigint |
|  | MaBM | nvarchar(20) |
|  | TenBM | nvarchar(150) |

#### `GiangVien`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | BoMonId | bigint |
| FK | CoSoId | bigint |
| UK | MaGV | nvarchar(20) |
|  | HoTen | nvarchar(100) |
|  | HocHam | nvarchar(30) |
|  | HocVi | nvarchar(30) |
|  | LoaiGV | enum(CoHuu,ThinhGiang,NgoaiTruong) |
|  | QuotaToiDa | int (5–10/đợt) |
|  | Email | nvarchar(150) |
|  | ConHoatDong | bit |

#### `SinhVien`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| UK | MaSV | nvarchar(20) |
|  | HoTen | nvarchar(100) |
|  | NgaySinh | date |
|  | KhoaHoc | int (vd 64, 65, 67) |
| FK | CTDTId | bigint |
| FK | CoSoId | bigint |
|  | TrangThaiHocTap | enum(DangHoc,NghiTamThoi,BuocThoiHoc,DaThoiHoc,DaTotNghiep) |
|  | NgayNhapHoc | date |
|  | Email | nvarchar(150) |

#### `ChuongTrinhDaoTao`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | KhoaId | bigint |
|  | MaCTDT | nvarchar(20) |
|  | TenCTDT | nvarchar(200) |
|  | Nganh | nvarchar(150) |
|  | He | enum(CuNhan,KySuChuyenSau) |
|  | ChuongTrinh | enum(DaiTra,CLC,TienTien) |
|  | TongTCYeuCau | int |
|  | TCDATN | int (7–12) |
|  | TCTTTN | int |
|  | CoHocPhanThayThe | bit |

#### `TaiKhoan`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| UK | TenDangNhap | nvarchar(50) |
|  | Email | nvarchar(150) |
|  | GiangVienId | bigint |
|  | SinhVienId | bigint |
|  | LoaiTK | enum(NoiBo,SV,GV,HeThongNgoai) |
|  | ConHoatDong | bit |

#### `VaiTro`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| UK | MaVaiTro | nvarchar(30) |
|  | TenVaiTro | nvarchar(100) |
|  | MoTa | nvarchar(300) |

#### `TaiKhoanVaiTro`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | TaiKhoanId | bigint |
| FK | VaiTroId | bigint |
|  | CoSoId | bigint |
|  | KhoaId | bigint |
|  | BoMonId | bigint |

**Quan hệ:**

- `Khoa.CoSoId` → `CoSo.Id` (n : 1)
- `BoMon.KhoaId` → `Khoa.Id` (n : 1)
- `GiangVien.BoMonId` → `BoMon.Id` (n : 1)
- `GiangVien.CoSoId` → `CoSo.Id` (n : 1)
- `ChuongTrinhDaoTao.KhoaId` → `Khoa.Id` (n : 1)
- `SinhVien.CTDTId` → `ChuongTrinhDaoTao.Id` (n : 1)
- `SinhVien.CoSoId` → `CoSo.Id` (n : 1)
- `TaiKhoan.GiangVienId` → `GiangVien.Id` (n : 0..1)
- `TaiKhoan.SinhVienId` → `SinhVien.Id` (n : 0..1)
- `TaiKhoanVaiTro.TaiKhoanId` → `TaiKhoan.Id` (n : 1)
- `TaiKhoanVaiTro.VaiTroId` → `VaiTro.Id` (n : 1)

**Ghi chú thiết kế:**

- Phân quyền theo cơ sở → khoa → bộ môn: TaiKhoanVaiTro có phạm vi (CoSoId/KhoaId/BoMonId, NULL = rộng hơn).
- Vai trò theo từng SV (GVHD, GVĐD, đồng HD, thành viên HĐ) KHÔNG cấp ở đây mà nằm ở PhanCong / ThanhVienHoiDong.
- GV ngoài trường: LoaiGV = NgoaiTruong, bắt buộc có GV cơ hữu cùng đứng tên (B11) · Quota GV theo học hàm/học vị, Bộ môn phân công (B03).

### ERD-02 · Cấu hình & dữ liệu đồng bộ

#### `RuleSet`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
|  | MaRuleSet | nvarchar(20) |
|  | TenRuleSet | nvarchar(150) |
|  | CanCuPhapLy | nvarchar(300) |
|  | MaxTCChuaTichLuy | int (=10) |
|  | GpaBaoVeMin | decimal(3,2) (1.90) |
|  | GpaTotNghiepMin | decimal(3,2) (2.00) |
|  | DiemDatDATN | decimal(3,1) (5.5) |
|  | TrongSoQT | decimal(3,2) (0.40) — O1 đã chốt: 0,4 × QT + 0,6 × BV toàn trường (QĐ 2006/QĐ-ĐHGTVT); HĐ = 1 − QT |
|  | HeSoThoiGianToiDa | decimal(3,1) (2.0) |
|  | MinTVHoiDong | int (3) |
|  | MaxTVHoiDong | int (5) |
|  | NguongHaHangHocLaiPct | decimal(4,1) ⚠O6 |
|  | NguongXepLoaiXuatSac | decimal(3,2) (3.60) — G05: UTC-2021 theo TT 08/2021 (BA đã đối chiếu); UTC-2026 chờ quy chế mới |
|  | NguongXepLoaiGioi | decimal(3,2) (3.20) — G05: UTC-2021 theo TT 08/2021 (BA đã đối chiếu, Giỏi 3,20–<3,60); UTC-2026 chờ quy chế mới |
|  | NguongXepLoaiKha | decimal(3,2) (2.50) — G05: UTC-2021 theo TT 08/2021 (BA đã đối chiếu, Khá 2,50–<3,20); UTC-2026 chờ quy chế mới |
|  | ChanXetKhiThieuBanCuoi | bit (1) — G01: chặn đẩy xét khi thiếu bản cuối |
|  | SoNgayNopBanCuoi | int (14) — hạn nộp bản cuối, ngày lịch sau bảo vệ |
|  | HaHangKhiKyLuat | bit |
|  | HieuLucTu | date |
|  | HieuLucDen | date null |
|  | DaVoHieu | bit (0) — O2 đã chốt: RuleSet vô hiệu không gán được cho khóa (UTC-2026 = 1); chỉ đổi qua migration |

#### `RuleSetKhoaHoc`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | RuleSetId | bigint |
|  | KhoaHocTu | int |
|  | KhoaHocDen | int null |

> O2 đã chốt (23/11/2026): cột `CanXacNhan` đã bỏ; dữ liệu chuẩn là MỘT dòng `KhoaHocTu = 1, KhoaHocDen = NULL → UTC-2021`.

#### `ThamSoBoMon`

> O1 đã chốt (23/11/2026): bỏ `TrongSoQT`/`TrongSoHD` – Bộ môn không đổi trọng số.

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | BoMonId | bigint |
| FK | RuleSetId | bigint |
|  | TachDiemKhac | bit (false) |
|  | SoNgaySuaGapToiDa | tinyint (1–3) |
|  | DungHanKhiNghiTamThoi | bit ⚠O4 |

#### `ThamSoDaoVan`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | KhoaId | bigint |
|  | RuleSetId | bigint |
|  | ChuongTrinh | enum(DaiTra,CLC,TienTien) |
|  | Bat | bit |
|  | NguongPhanTram | decimal(4,1) (20–25) |

#### `HocPhan`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| UK | MaHP | nvarchar(20) |
|  | TenHP | nvarchar(200) |
|  | SoTC | int |
|  | LoaiHP | enum(GDQP,GDTC,TTTN,DATN,Thuong) |
|  | TinhDiem | bit |

#### `CTDTHocPhan`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | CTDTId | bigint |
| FK | HocPhanId | bigint |
|  | HocKyKeHoach | int |
|  | LaHPThayTheDATN | bit |

#### `ThongTinTienDoSV`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
|  | SinhVienId | bigint |
|  | KyCuoiKeHoach | nvarchar(10) |
|  | HanToiDa | date (2× chuẩn) |
|  | DungTienDo | bit |
|  | ChungChiNgoaiNgu | bit null — G03 (chỉ cảnh báo); null = chưa có dữ liệu |
|  | ChungChiGDQP | bit null — G03 (chỉ cảnh báo) |
|  | ChungChiGDTC | bit null — G03 (chỉ cảnh báo) |
|  | DongBoLuc | datetime2 |

#### `BangDiem`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SinhVienId | bigint |
| FK | HocPhanId | bigint |
|  | HocKy | nvarchar(10) |
|  | LanHoc | int |
|  | Diem10 | decimal(3,1) null |
|  | DiemChu | nvarchar(2) |
|  | Diem4 | decimal(2,1) |
|  | TrangThaiDiem | enum(Dat,I,X,R,DangHoc,Rot) |
|  | NguonDongBo | nvarchar(30) |
|  | DongBoLuc | datetime2 |

#### `KyLuatSV`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SinhVienId | bigint |
|  | MucKyLuat | nvarchar(50) |
|  | TuNgay | date |
|  | DenNgay | date null |
|  | DinhChiHocTap | bit |
|  | TruyCuuHinhSu | bit |
|  | NguonCTSV | nvarchar(30) |

**Quan hệ:**

- `RuleSetKhoaHoc.RuleSetId` → `RuleSet.Id` (n : 1)
- `ThamSoBoMon.BoMonId` → `BoMon.Id` (n : 1)
- `ThamSoBoMon.RuleSetId` → `RuleSet.Id` (n : 1)
- `ThamSoDaoVan.KhoaId` → `Khoa.Id` (n : 1)
- `ThamSoDaoVan.RuleSetId` → `RuleSet.Id` (n : 0..1)
- `CTDTHocPhan.CTDTId` → `ChuongTrinhDaoTao.Id` (n : 1)
- `CTDTHocPhan.HocPhanId` → `HocPhan.Id` (n : 1)
- `ThongTinTienDoSV.SinhVienId` → `SinhVien.Id` (1 : 1)
- `BangDiem.SinhVienId` → `SinhVien.Id` (n : 1)
- `BangDiem.HocPhanId` → `HocPhan.Id` (n : 1)
- `KyLuatSV.SinhVienId` → `SinhVien.Id` (n : 1)

**Ghi chú thiết kế:**

- RuleSet gắn theo KHÓA của sinh viên (qua RuleSetKhoaHoc), KHÔNG gắn vào đợt. O2 đã chốt: hiện mọi khóa (K64, K66, K67…) áp UTC-2021; cơ chế giữ nguyên để dùng khi có quy chế mới.
- Điểm/GPA dùng DECIMAL, làm tròn half-up 2 chữ số (1,895 → 1,90). Không dùng float. TC chưa tích lũy = điểm I, X, đang học, nợ (R = đã tích lũy, không vào GPA).
- BangDiem, KyLuatSV, ThongTinTienDoSV, HocPhan/CTDTHocPhan: dữ liệu ĐỒNG BỘ từ QLĐT / CTSV (API hoặc import), hệ thống ĐATN chỉ đọc.
- Trọng số QT/HĐ: O1 đã chốt 0,4/0,6 cho toàn trường, đặt ở RuleSet UTC-2021 (`TrongSoQT = 0,40`, HĐ = 1 − QT). ThamSoBoMon KHÔNG có trọng số; API tham số Bộ môn từ chối trường trọng số (400).

### ERD-03 · Đợt & xét điều kiện giao

#### `DotDATN`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | CoSoId | bigint |
| UK | MaDot | nvarchar(20) |
|  | TenDot | nvarchar(150) |
|  | NamHoc | nvarchar(9) |
|  | HocKy | tinyint |
|  | NgayBatDau | date |
|  | SoTuan | tinyint (12–13) |
|  | NgayNopQuyenHan | date |
|  | TrangThai | enum(Mo,DangChay,Dong) |

#### `SVTrongDot`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | DotId | bigint |
| FK | SinhVienId | bigint |
| FK | CTDTId | bigint |
| FK | CoSoId | bigint |
|  | TrangThai | enum (xem State machine) |
|  | CoNoTinChi | bit |
|  | ChuaQuaTTTN | bit |
|  | DeTaiId | bigint |
|  | QuyetDinhGiaoId | bigint |
|  | LanLamLai | int |
|  | HoSoTruocId | bigint |
|  | NgayHanHoanBaoVe | date null |
|  | RowVersion | rowversion |

#### `XetDieuKien`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
|  | LoaiXet | enum(Giao,BaoVe,XetLai) |
| FK | RuleSetId | bigint |
|  | RuleVersion | nvarchar(20) |
|  | ThoiDiemXet | datetime2 |
|  | NguoiChayId | bigint |
|  | KetQua | nvarchar(40) |
|  | TCChuaTichLuy | int |
|  | GpaTichLuy | decimal(3,2) |
|  | K1_KyLuat | bit null |
|  | K2_GVHD | bit null |
|  | K3_GVDD | bit null |
|  | K4_DuTC | bit null |
|  | K5_Gpa | bit null |
|  | K6_TTTN | bit null |
|  | LyDo | nvarchar(500) |

#### `XetDieuKienChiTiet`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | XetDieuKienId | bigint |
| FK | HocPhanId | bigint |
|  | SoTC | int |
|  | LoaiNo | enum(No,DangHoc,DiemI,DiemX,TTTNCong) |
|  | BiLoaiTru | bit |

**Quan hệ:**

- `DotDATN.CoSoId` → `CoSo.Id` (n : 1)
- `SVTrongDot.DotId` → `DotDATN.Id` (n : 1)
- `SVTrongDot.SinhVienId` → `SinhVien.Id` (n : 1)
- `SVTrongDot.CTDTId` → `ChuongTrinhDaoTao.Id` (n : 1)
- `SVTrongDot.CoSoId` → `CoSo.Id` (n : 1)
- `SVTrongDot.DeTaiId` → `DeTai.Id` (n : 0..1)
- `SVTrongDot.QuyetDinhGiaoId` → `QuyetDinh.Id` (n : 0..1)
- `XetDieuKien.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `XetDieuKien.RuleSetId` → `RuleSet.Id` (n : 1)
- `XetDieuKienChiTiet.XetDieuKienId` → `XetDieuKien.Id` (n : 1)
- `XetDieuKienChiTiet.HocPhanId` → `HocPhan.Id` (n : 1)

**Ghi chú thiết kế:**

- SVTrongDot = 1 hồ sơ ĐATN của 1 SV trong 1 đợt (UK: DotId + SinhVienId + CTDTId; học 2 CTĐT = 2 hồ sơ). Trạng thái, phiếu giao NV, quyển, điểm đều đi theo hồ sơ này (kể cả nhóm 2–3 SV).
- XetDieuKien lưu SNAPSHOT mỗi lần xét: rule_version, TC chưa tích lũy, GPA, K1–K6, chi tiết học phần nợ → dùng giải trình khiếu nại. Không xóa, không sửa.
- Mọi chuyển TrangThai đi qua một service duy nhất DATNWorkflow.transition() (kiểm quyền + điều kiện + ghi LichSuTrangThai/AuditLog – xem ERD-07).
- HoSoTruocId + LanLamLai: liên kết hồ sơ làm lại (ảnh hưởng hạ hạng tốt nghiệp).

### ERD-04 · Đề tài, phân công, tiến độ

#### `MocTienDo`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | DotId | bigint |
|  | MaMoc | enum(M1,M2,M3) |
|  | TuanTu | tinyint |
|  | TuanDen | tinyint |
|  | NgayHan | date |
|  | YeuCauToiThieuPct | decimal(5,2) null (M2 |
|  | MoTa | nvarchar(300) |

#### `DeTai`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | DotId | bigint |
| FK | BoMonId | bigint |
|  | TenDeTai | nvarchar(500) |
|  | MoTa | nvarchar(max) |
|  | LoaiDeTai | enum(LyThuyet,CheTao,HeThong) |
|  | MaxSV | tinyint (mặc định 1, tối đa 3) |
|  | NguonDeXuat | enum(GV,SV) |
|  | GVDeXuatId | bigint |
|  | SVDeXuatId | bigint |
|  | TrangThaiDuyet | enum(Nhap,ChoDuyet,DaDuyet,TuChoi) |
|  | NguoiDuyetId | bigint |
|  | NgayDuyet | datetime2 null |
|  | CanhBaoTrung | bit |

#### `BaoCaoTienDo`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
| FK | MocTienDoId | bigint |
|  | NgayNop | datetime2 |
|  | FileId | bigint |
|  | TyLeHoanThanhPct | decimal(5,2) |
|  | GVHDNhanXet | nvarchar(1000) |
|  | DongHDNhanXet | nvarchar(1000) |
|  | DiemTienDo | decimal(3,1) null |
|  | KetQua | enum(Dat,CanhBao,KhongNop) |
|  | CanhBaoGuiLuc | datetime2 null |

#### `DangKyNguyenVong`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
| FK | DeTaiId | bigint |
|  | ThuTuNguyenVong | tinyint |
|  | TrangThai | enum(ChoDuyet,TrungTuyen,Truot) |
|  | NgayDangKy | datetime2 |

#### `PhanCong`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
| FK | GiangVienId | bigint |
|  | VaiTro | enum(GVHD,GVDD,DongHD) |
|  | NgayBatDau | date |
|  | NgayKetThuc | date null |
|  | LyDoThayDoi | nvarchar(300) |
|  | QuyetDinhId | bigint |
|  | DuocNhapDiem | bit |
|  | TuKhaiXungDot | bit |
|  | VuotQuotaDuyetBoiId | bigint null |

#### `PhieuGiaoNhiemVu`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
|  | NoiDungNhiemVu | nvarchar(max) |
|  | YeuCauSanPham | nvarchar(max) |
|  | NgayGiao | date |
|  | FileId | bigint null |

**Quan hệ:**

- `MocTienDo.DotId` → `DotDATN.Id` (n : 1)
- `DeTai.DotId` → `DotDATN.Id` (n : 1)
- `DeTai.BoMonId` → `BoMon.Id` (n : 1)
- `DeTai.GVDeXuatId` → `GiangVien.Id` (n : 0..1)
- `BaoCaoTienDo.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `BaoCaoTienDo.MocTienDoId` → `MocTienDo.Id` (n : 1)
- `DangKyNguyenVong.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `DangKyNguyenVong.DeTaiId` → `DeTai.Id` (n : 1)
- `PhanCong.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `PhanCong.GiangVienId` → `GiangVien.Id` (n : 1)
- `PhanCong.QuyetDinhId` → `QuyetDinh.Id` (n : 0..1)
- `PhieuGiaoNhiemVu.SVTrongDotId` → `SVTrongDot.Id` (n : 1)

**Ghi chú thiết kế:**

- Đề tài 1–n SV (mặc định MaxSV = 1; nhóm 2–3 chỉ khi đề tài chế tạo/hệ thống lớn và Bộ môn duyệt). Phiếu giao NV, quyển, điểm theo TỪNG SV. SVTrongDot.DeTaiId trỏ về DeTai.
- PhanCong: 1 SV có 1 GVHD + 1 GVĐD (+ đồng HD). Chặn cứng GVĐD = GVHD (B06) và xung đột lợi ích (B07). Vượt quota: chặn, Trưởng BM duyệt ngoại lệ có log (B03).
- Đổi GVHD sau QĐ giao: đóng dòng cũ (NgayKetThuc), tạo dòng mới kèm QuyetDinhId; giữ lịch sử điểm tiến độ (B08). Đồng HD ngoài trường chỉ nhận xét, điểm do GV cơ hữu nhập (O8).
- 3 mốc: tuần 3–4 duyệt đề cương/Chương 1 · tuần 8–9 tiến độ 60–70% · tuần 12–13 duyệt 100% và nộp quyển. Bỏ 2 mốc → GVHD có thể đề nghị dừng (RUT).

### ERD-05 · Quyển, đọc duyệt, đạo văn

#### `PhienBanQuyen`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
|  | SoPhienBan | int |
|  | LoaiBan | enum(NopQuyen,BanSuaGap,BanSuaSauBV,BanCuoi) |
|  | FileId | bigint |
|  | HashSHA256 | char(64) |
|  | KichThuocByte | bigint |
|  | NgayNop | datetime2 |
|  | NopQuaHan | bit |
|  | LaBanBaoVe | bit |

#### `YKienGVHD`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
| FK | GiangVienId | bigint |
|  | DongY | bit |
|  | LyDoKhongDongY | nvarchar(1000) (bắt buộc nếu DongY = 0) |
|  | DiemGVHD | decimal(3,1) null |
|  | DiemKhac | decimal(3,1) null (chỉ khi TachDiemKhac) |
|  | NgayCho | datetime2 |

#### `KetQuaDocDuyet`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
| FK | PhienBanQuyenId | bigint |
| FK | GVDDId | bigint |
|  | VongDoc | tinyint (1 hoặc 2) |
|  | KetQua | enum(DongY,SuaGap,KhongDongY) |
|  | NhanXet | nvarchar(2000) |
|  | HanSuaDen | date null (1–3 ngày) |
|  | DiemGVDD | decimal(3,1) null |
|  | NgayQuyet | datetime2 null |

#### `KetQuaKiemTraDaoVan`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | PhienBanQuyenId | bigint |
|  | PhanMemQuet | nvarchar(50) |
|  | TyLeTrungPct | decimal(5,2) |
|  | NguongApDungPct | decimal(5,2) |
|  | VuotNguong | bit |
|  | FileBaoCaoId | bigint null |
|  | NgayQuet | datetime2 |

#### `LuuTruThuVien`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | PhienBanQuyenId | bigint |
| FK | NguoiNhanId | bigint |
|  | NgayNhan | datetime2 |
|  | MaLuuTru | nvarchar(50) |
|  | GVHDXacNhan | bit |
|  | NgayGVHDXacNhan | datetime2 null |
|  | GhiChu | nvarchar(300) |

**Quan hệ:**

- `PhienBanQuyen.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `YKienGVHD.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `YKienGVHD.GiangVienId` → `GiangVien.Id` (n : 1)
- `KetQuaDocDuyet.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `KetQuaDocDuyet.PhienBanQuyenId` → `PhienBanQuyen.Id` (n : 1)
- `KetQuaDocDuyet.GVDDId` → `GiangVien.Id` (n : 1)
- `KetQuaKiemTraDaoVan.PhienBanQuyenId` → `PhienBanQuyen.Id` (n : 1)
- `LuuTruThuVien.PhienBanQuyenId` → `PhienBanQuyen.Id` (n : 1)
- `LuuTruThuVien.NguoiNhanId` → `TaiKhoan.Id` (n : 1)

**Ghi chú thiết kế:**

- Lưu MỌI phiên bản quyển kèm HashSHA256: bản GVĐD đọc phải trùng bản bảo vệ (LaBanBaoVe = 1); phục vụ hậu kiểm đạo văn sau tốt nghiệp.
- Đọc duyệt: tối đa 1 vòng sửa gấp (VongDoc ≤ 2), lỗi nhỏ, hạn 1–3 ngày. Quá hạn: không mở vòng 2, GVĐD buộc chọn đồng ý / không đồng ý. 'Đồng ý' và điểm là 2 trường bắt buộc – thiếu thì không chốt DS bảo vệ (D10).
- Đạo văn chỉ quét khi ThamSoDaoVan.Bat = 1 (CLC/Tiên tiến, một số khoa Kinh tế/CNTT, ngưỡng 20–25%); Kỹ thuật đại trà tắt, GVHD/GVĐD tự kiểm soát.
- Xét bảo vệ K1–K6 đọc từ YKienGVHD, KetQuaDocDuyet, BangDiem, KyLuatSV và lưu snapshot ở XetDieuKien (ERD-03).

### ERD-06 · Hội đồng, bảo vệ, điểm

#### `HoiDong`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | DotId | bigint |
| FK | CoSoId | bigint |
| FK | KhoaId | bigint |
|  | MaHD | nvarchar(20) |
|  | TenHD | nvarchar(200) |
|  | HinhThuc | enum(TrucTiep,TrucTuyen) |
|  | LinkGhiHinh | nvarchar(500) null |
|  | QuyetDinhId | bigint |
|  | TrangThai | enum(Nhap,DaDuyet,DaMoPhien,DaChot) |

#### `ThanhVienHoiDong`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | HoiDongId | bigint |
| FK | GiangVienId | bigint |
|  | ChucDanh | enum(ChuTich,ThuKy,UyVien) |
|  | CoMat | bit |
|  | DongYTrucTuyen | bit null |
|  | ThayTheChoId | bigint |
|  | LyDoThayThe | nvarchar(300) |

#### `PhongBaoVe`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | CoSoId | bigint |
|  | TenPhong | nvarchar(50) |
|  | SucChua | int |
|  | ConSuDung | bit |

#### `LichHocKy`

Lịch học kỳ theo cơ sở (D01: hạn HOAN_BAO_VE = hết học kỳ liền kề; 23/11/2026, thay cấu hình appsettings). Bảng gốc có `CoSoId` (mỗi cơ sở UTC/UTC2 một lịch). UK (CoSoId, NamHoc, HocKy); CHECK HocKy 1–3 và NgayBatDau < NgayKetThuc. PĐT quản lý (quyền `LichHocKy.QuanLy`), có AuditLog. Mở đợt bị chặn nếu thiếu học kỳ liền kề (`UPM_DOT_THIEU_LICH_HOC_KY`); không xóa/đổi kỳ đang là học kỳ liền kề của đợt mở (`UPM_LICH_HOC_KY_DANG_DUNG`).

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | CoSoId | bigint |
|  | NamHoc | nvarchar(9) – "2026-2027" (cùng quy ước DotDATN.NamHoc) |
|  | HocKy | tinyint – 1, 2, 3 (hè) |
|  | NgayBatDau | date |
|  | NgayKetThuc | date |

#### `CaBaoVe`

Giờ của từng ca trong một đợt (Phần 11.6b · A3). UK (DotId, Ca). Ca đánh số 1..N liên tục; giờ bắt đầu trước giờ kết thúc; ca sau không bắt đầu trước khi ca trước kết thúc. Không bỏ ca đang có lịch (`LichBaoVe.Ca`).

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | DotId | bigint (→ DotDATN, bảng gốc có CoSoId) |
|  | Ca | tinyint |
|  | GioBatDau | time(0) |
|  | GioKetThuc | time(0) |

#### `LichBaoVe`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | HoiDongId | bigint |
| FK | SVTrongDotId | bigint |
| FK | PhongBaoVeId | bigint |
|  | NgayBaoVe | date |
|  | Ca | tinyint |
|  | ThuTu | int |
|  | TrangThai | enum(DuKien,DaBaoVe,VangCoLyDo,VangKhongLyDo,BaoVeBu) |
|  | TruDiemViPhamPct | decimal(4,1) |
|  | GhiChu | nvarchar(300) |

#### `PhieuDiem`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | LichBaoVeId | bigint |
| FK | ThanhVienHoiDongId | bigint |
|  | Diem | decimal(3,1) |
|  | NhanXet | nvarchar(1000) |
|  | NhapHo | bit |
| FK | NguoiNhapId | bigint |
|  | NgayNhap | datetime2 |
|  | DaNop | bit |

#### `BienBan`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | LichBaoVeId | bigint |
|  | ThuKyId | bigint |
|  | NoiDung | nvarchar(max) |
|  | FileId | bigint null |
|  | NgayLap | datetime2 |
|  | ChenhLechMax | decimal(3,1) |
|  | ChuTichXacNhan | bit |
|  | XacNhanLuc | datetime2 null |

#### `DiemDATN`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
|  | SVTrongDotId | bigint |
| FK | RuleSetId | bigint |
|  | RuleVersion | nvarchar(20) |
|  | DiemGVHD | decimal(3,1) |
|  | DiemGVDD | decimal(3,1) |
|  | DiemKhac | decimal(3,1) null |
|  | DiemQuaTrinh | decimal(3,1) |
|  | DiemBaoVe | decimal(3,1) |
|  | TrongSoQT | decimal(3,2) |
|  | TrongSoHD | decimal(3,2) |
|  | DiemDATN | decimal(3,1) |
|  | DiemChu | nvarchar(2) |
|  | DiemHe4 | decimal(2,1) |
|  | Dat | bit (≥ 5,5) |
|  | ChotLuc | datetime2 null |
|  | ChotBoiId | bigint |
|  | QuyetDinhSuaDiemId | bigint |

**Quan hệ:**

- `HoiDong.DotId` → `DotDATN.Id` (n : 1)
- `HoiDong.CoSoId` → `CoSo.Id` (n : 1)
- `HoiDong.QuyetDinhId` → `QuyetDinh.Id` (n : 0..1)
- `ThanhVienHoiDong.HoiDongId` → `HoiDong.Id` (n : 1)
- `ThanhVienHoiDong.GiangVienId` → `GiangVien.Id` (n : 1)
- `CaBaoVe.DotId` → `DotDATN.Id` (n : 1)
- `LichBaoVe.HoiDongId` → `HoiDong.Id` (n : 1)
- `LichBaoVe.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `LichBaoVe.PhongBaoVeId` → `PhongBaoVe.Id` (n : 1)
- `PhieuDiem.LichBaoVeId` → `LichBaoVe.Id` (n : 1)
- `PhieuDiem.ThanhVienHoiDongId` → `ThanhVienHoiDong.Id` (n : 1)
- `BienBan.LichBaoVeId` → `LichBaoVe.Id` (n : 1)
- `BienBan.ThuKyId` → `ThanhVienHoiDong.Id` (n : 1)
- `DiemDATN.SVTrongDotId` → `SVTrongDot.Id` (1 : 1)
- `DiemDATN.RuleSetId` → `RuleSet.Id` (n : 1)
- `DiemDATN.QuyetDinhSuaDiemId` → `QuyetDinh.Id` (n : 0..1)

**Ghi chú thiết kế:**

- Điểm: QT = round1(TBC(GVHD, GVĐD, [Khác nếu tách])) · Bảo vệ = round1(TBC phiếu của TV CÓ MẶT) · ĐATN = round1(QT×a + BV×b), ĐẠT khi ≥ 5,5 (D, D+ là KHÔNG ĐẠT với ĐATN). a/b = 0,4/0,6 theo RuleSet (O1 đã chốt, không theo Bộ môn).
- Hội đồng 3–5 người; mở phiên cần CT + TK + 1 UV (HĐ 3) hoặc CT + TK + 2 UV (HĐ 5). Trực tuyến: ≥ 3 TV, TẤT CẢ đồng ý, có link ghi hình – thiếu thì chặn MỞ PHIÊN và chặn chốt điểm (E08, BA xác nhận). GVHD được ngồi HĐ của SV mình, chấm phiếu độc lập.
- Mỗi TV có mặt phải có PhieuDiem trước khi chốt. Chênh lệch ≥ 2,0 điểm: cảnh báo, Chủ tịch xác nhận (BienBan.ChuTichXacNhan) ⚠O9. Thư ký nhập hộ: NhapHo = 1.
- Sửa điểm sau chốt: chỉ Phòng ĐT, bắt buộc QuyetDinhSuaDiemId + AuditLog. Điểm theo cá nhân, kể cả khi cùng nhóm.

### ERD-07 · Quyết định, đơn từ, log

#### `QuyetDinh`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | CoSoId | bigint |
|  | SoQuyetDinh | nvarchar(50) |
|  | NgayKy | date |
|  | LoaiQD | enum(GiaoDATN,DieuChinh,ThanhLapHD,SuaDiem,Khac) |
|  | NguoiKy | nvarchar(100) |
|  | FileScanId | bigint null |
|  | DaKhoaDuLieu | bit (true khi BAN HÀNH: có số và bản scan, khóa dữ liệu liên quan – P2.1c) |
|  | TrangThai | enum(Nhap,BanHanh) – mặc định Nhap; dữ liệu cũ là BanHanh (migration QuyetDinhNhapBanHanh) |
|  | QuyetDinhGocId | bigint null (FK tự tham chiếu): quyết định điều chỉnh trỏ tới quyết định gốc đã ban hành |
|  | GhiChu | nvarchar(300) |

#### `QuyetDinhDoiTuong`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | QuyetDinhId | bigint |
|  | SVTrongDotId | bigint |
|  | HoiDongId | bigint null |
|  | PhanCongId | bigint null |
|  | DiemDATNId | bigint null |

#### `DonTu`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
|  | LoaiDon | enum(DoiDeTai,GiaHan,HoanBaoVe,VangBaoVe,XinDung,KhieuNai,KhieuNaiXetGiao,PhucKhao,TamDung) |
|  | NoiDung | nvarchar(max) |
|  | FileMinhChungId | bigint null |
|  | NgayGui | datetime2 |
|  | TrangThai | enum(ChoXuLy,DaDuyet,TuChoi) |
|  | NguoiXuLyId | bigint |
|  | KetQuaXuLy | nvarchar(1000) |
|  | NgayXuLy | datetime2 null |
|  | HanMoi | date null (hạn mới khi gia hạn C05) |
|  | HanXuLy | date null (hạn xử lý theo CauHinhLuongDon, chụp lúc gửi – Phần 13.4) |
|  | QuyetDinhId | bigint |

#### `CauHinhLuongDon` (Phần 13.4)

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
|  | LoaiDon | enum; UNIQUE (LoaiDon, BuocSo) |
|  | BuocSo | int (≥ 1, liên tục từ 1); bước thứ mấy trong luồng N bước (P2.1b) |
|  | VaiTroDuyet | enum(GVHD,TruongBoMon,PhongDaoTao) |
|  | PhamVi | enum(CoSo,BoMon,HoSoGVHD): phạm vi dữ liệu của người duyệt ở bước này |
|  | SoNgayXuLy | int (> 0): hạn xử lý của bước |

Dữ liệu seed (P2.3): TamDung một bước → PhongDaoTao, phạm vi CoSo, 7 ngày (quyết định BA); GiaHan một bước → GVHD, phạm vi HoSoGVHD, 7 ngày; XinDung một bước → TruongBoMon, phạm vi BoMon, 7 ngày. Loại đơn khác (đổi GVHD, đổi đề tài, nghỉ bảo vệ, khiếu nại, phúc khảo) chưa có dòng cấu hình và vẫn dùng luồng riêng (P2.3 còn lại). DonTu.BuocHienTai (int, mặc định 1) là bước đang chờ; bước cuối đồng ý thì DaDuyet.

#### `HoSoLiemChinh` (Phần 13.6, D11/G06)

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint (lọc phạm vi qua SVTrongDot.CoSoId) |
| FK | KetQuaKiemTraDaoVanId | bigint null (kết quả đạo văn vượt ngưỡng đã mở hồ sơ) |
|  | TrangThai | enum(DangXuLy,DaKetLuan) |
|  | HauKiemSauTotNghiep | bit (mở lại sau tốt nghiệp, G06) |
|  | NgayMo | datetime2 |
|  | LyDoMo | nvarchar(500) |
|  | GhiNhan | nvarchar(max) null |
|  | CoViPham | bit null (null = chưa kết luận) |
|  | KetLuan | nvarchar(max) null |
|  | NgayKetLuan | datetime2 null |
|  | NguoiKetLuanId | bigint null |
|  | FileDinhKemId | bigint null |

Quy tắc: một SV chỉ có một hồ sơ DangXuLy tại một thời điểm; kết luận vi phạm là đầu vào G05 (`HaHangKhiViPhamLiemChinh`).

#### `LichSuTrangThai`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
|  | TuTrangThai | nvarchar(30) |
|  | DenTrangThai | nvarchar(30) |
|  | LyDo | nvarchar(500) |
|  | NguoiThucHienId | bigint |
|  | QuyetDinhId | bigint |
|  | ThoiDiem | datetime2 |

#### `AuditLog`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
|  | ThoiDiem | datetime2 |
|  | NguoiDungId | bigint |
|  | CoSoId | bigint |
|  | LoaiDoiTuong | nvarchar(50) |
|  | DoiTuongId | bigint |
|  | HanhDong | enum(Insert,Update,Delete,Transition) |
|  | GiaTriCu | nvarchar(max) JSON |
|  | GiaTriMoi | nvarchar(max) JSON |
|  | SoQDBatBuoc | nvarchar(50) null |
|  | IpAddress | nvarchar(45) |

#### `LichNhacViec`

| Khóa | Cột | Kiểu / ghi chú |
|---|---|---|
| PK | Id | bigint |
| FK | SVTrongDotId | bigint |
|  | LoaiNhac | enum(MocTienDo,HanDocDuyet,HanSuaGap,HanHocKyLienKe,HanBanCuoi) |
|  | HanNgay | date |
|  | DaGui | bit |
|  | GuiLuc | datetime2 null |

**Quan hệ:**

- `QuyetDinh.CoSoId` → `CoSo.Id` (n : 1)
- `QuyetDinhDoiTuong.QuyetDinhId` → `QuyetDinh.Id` (n : 1)
- `QuyetDinhDoiTuong.SVTrongDotId` → `SVTrongDot.Id` (n : 0..1)
- `DonTu.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `DonTu.QuyetDinhId` → `QuyetDinh.Id` (n : 0..1)
- `LichSuTrangThai.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `AuditLog.NguoiDungId` → `TaiKhoan.Id` (n : 0..1)
- `LichNhacViec.SVTrongDotId` → `SVTrongDot.Id` (n : 1)
- `DonTu.NguoiXuLyId` → `TaiKhoan.Id` (n : 0..1)

**Ghi chú thiết kế:**

- QuyetDinh là thực thể (giao ĐATN, điều chỉnh, thành lập HĐ, sửa điểm): hệ thống chỉ lưu số QĐ, ngày ký, file scan; gắn số QĐ thì KHÓA dữ liệu liên quan (DaKhoaDuLieu). Hiệu trưởng/lãnh đạo PH ký ngoài hệ thống.
- QuyetDinhDoiTuong: QĐ áp cho nhiều đối tượng (SV, HĐ, phân công, điểm) – chỉ 1 trong các cột đối tượng có giá trị mỗi dòng (có thể đổi sang bảng riêng nếu muốn FK cứng).
- LichSuTrangThai + AuditLog ghi MỌI thay đổi điểm, trạng thái, phân công; sửa điểm sau chốt bắt buộc SoQDBatBuoc. Mọi bảng nghiệp vụ nên có CoSoId để phân quyền theo cơ sở.
- LichNhacViec cho Scheduler: 3 mốc tiến độ, hạn đọc duyệt, hạn sửa gấp 1–3 ngày, hạn học kỳ liền kề, hạn nộp bản cuối. DonTu.PhucKhao: luồng xử lý thủ công bởi Phòng ĐT (O5).

## 2. Máy trạng thái `SVTrongDot.TrangThai`

| Mã | Từ → Đến | Điều kiện / người thực hiện |
|---|---|---|
| T01 | CHO_XET → KHONG_DU_DK | Job xét giao (Phòng ĐT): nợ > 10 TC, kỷ luật / TNHS, trạng thái học tập, quá thời gian tối đa |
| T02 | CHO_XET → KHONG_DU_DK_CHUYEN_THAY_THE | Như T01 nhưng CTĐT có học phần thay thế ĐATN (khối Kinh tế / Cử nhân) → đăng ký HP thay thế |
| T03 | CHO_XET → DA_GIAO | Đủ ĐK + có đề tài + có số Quyết định giao |
| T04 | DA_GIAO → DANG_THUC_HIEN | Hệ thống – job (đến ngày bắt đầu đợt, job hằng ngày) |
| T05 | DANG_THUC_HIEN → TAM_DUNG | Nghỉ học tạm thời giữa chừng (Phòng ĐT); giữ đề tài, vào đợt mới khi quay lại |
| T06 | DANG_THUC_HIEN → RUT | SV xin dừng / GVHD đề nghị dừng do bỏ 2 mốc tiến độ (Bộ môn duyệt); đăng ký lại tính là làm lại |
| T07 | DANG_THUC_HIEN → DA_NOP_QUYEN | * SV nộp quyển ở tuần 12–13 (trong thời hạn, hoặc Bộ môn / Phòng ĐT mở lại có log) |
| T08 | DA_NOP_QUYEN → YEU_CAU_CHINH_SUA | GVĐD: lỗi nhỏ → hạn 1–3 ngày trước buổi bảo vệ |
| T09 | YEU_CAU_CHINH_SUA → DA_NOP_QUYEN | SV nộp bản sửa → GVĐD đọc lại (tối đa 1 vòng); quá hạn → GVĐD buộc chọn đồng ý / không |
| T10 | DA_NOP_QUYEN → DUOC_BAO_VE | Bảng quyết định (K1–K6 đều đạt) → xếp vào Hội đồng |
| T11 | DA_NOP_QUYEN → HOAN_BAO_VE | K1–K3 đạt, thiếu K4 / K5 / K6 (nợ TC, GPA < 1,90, chưa đạt TTTN – O3) |
| T12 | DA_NOP_QUYEN → PHAI_LAM_LAI | K1 ✘, hoặc GVHD không đồng ý (lưu lý do), hoặc GVĐD 'không đồng ý cho bảo vệ' |
| T13 | HOAN_BAO_VE → DUOC_BAO_VE | K4–K6 đạt trong học kỳ liền kề (job xét lại khi đồng bộ điểm) |
| T14 | HOAN_BAO_VE → PHAI_LAM_LAI | Job hết hạn (hết học kỳ liền kề), thông báo SV + GVHD |
| T15 | DUOC_BAO_VE → PHAI_LAM_LAI | K1 ✘ tại ngày bảo vệ (kiểm tra lại khi mở phiên) |
| T16 | DUOC_BAO_VE → HOAN_BAO_VE | Vắng có lý do chính đáng → bảo vệ bù |
| T17 | DUOC_BAO_VE → DA_BAO_VE | * Bảo vệ xong, đủ phiếu điểm của TV có mặt |
| T18 | DA_BAO_VE → DAT | Chốt điểm, điểm ĐATN ≥ 5,5 |
| T19 | DA_BAO_VE → KHONG_DAT | Chốt điểm < 5,5, hoặc vắng không lý do (điểm bảo vệ 0) |
| T20 | KHONG_DAT → PHAI_LAM_LAI | Tự động |
| T21 | DAT → CHO_BAN_CUOI | Đạt: chờ SV nộp bản sửa sau bảo vệ |
| T22 | CHO_BAN_CUOI → HOAN_TAT | GVHD xác nhận + Thư viện nhận bản cuối (không nộp: mặc định chặn xét tốt nghiệp – O7) |

PHAI_LAM_LAI và KHONG_DU_DK kết thúc hồ sơ hiện tại; đợt sau tạo hồ sơ SVTrongDot mới, liên kết HoSoTruocId, LanLamLai + 1 (tính là học lại). Các dòng đánh dấu * là chuyển trạng thái ngầm định mà đặc tả không liệt kê điều kiện – cần dev/BA xác nhận. Màu: xanh dương = luồng chính · cam = chờ · đỏ = kết thúc không đạt/rút · xanh lá = hoàn tất.

## 3. Use case theo gói

### UC-1 · Đợt & xét điều kiện giao

| Use case | Actor | Quan hệ |
|---|---|---|
| Mở đợt ĐATN | Phòng Đào tạo |  |
| Cấu hình mốc thời gian, tham số | Phòng Đào tạo |  |
| Xét điều kiện giao ĐATN | Phòng Đào tạo | «include» Đồng bộ điểm, tín chỉ; «include» Kiểm tra kỷ luật; được «extend» bởi Chuyển HP thay thế (khối Kinh tế) |
| Ghi nhận Quyết định giao ĐATN | Phòng Đào tạo |  |
| Gửi / xử lý khiếu nại kết quả xét | Phòng Đào tạo, Sinh viên |  |
| Xem kết quả xét điều kiện | Sinh viên |  |
| Quản lý RuleSet theo khóa | Quản trị hệ thống |  |
| Quản lý tài khoản, phân quyền | Quản trị hệ thống |  |
| Đồng bộ điểm, tín chỉ | Hệ thống QL đào tạo | được «include» bởi Xét điều kiện giao ĐATN |
| Kiểm tra kỷ luật | Phòng CTSV | được «include» bởi Xét điều kiện giao ĐATN |
| Chuyển HP thay thế (khối Kinh tế) |  | «extend» Xét điều kiện giao ĐATN |

### UC-2 · Đề tài & phân công

| Use case | Actor | Quan hệ |
|---|---|---|
| Đề xuất đề tài | GVHD | «include» Cảnh báo trùng đề tài |
| Duyệt SV đăng ký đề tài | GVHD |  |
| Xác nhận đề tài SV tự đề xuất | GVHD |  |
| Đăng ký nguyện vọng đề tài | Sinh viên |  |
| Tự đề xuất đề tài | Sinh viên |  |
| Gửi đơn đổi đề tài / đổi GVHD | Sinh viên |  |
| Duyệt đề tài | Trưởng Bộ môn |  |
| Phân công GVHD, GVĐD | Trưởng Bộ môn | «include» Kiểm tra quota, xung đột (GVĐD ≠ GVHD); được «extend» bởi Duyệt vượt quota |
| Duyệt nhóm 2–3 SV | Trưởng Bộ môn |  |
| Duyệt đơn đổi đề tài / GVHD | Trưởng Bộ môn | «include» Ghi nhận QĐ điều chỉnh |
| Cảnh báo trùng đề tài |  | được «include» bởi Đề xuất đề tài |
| Kiểm tra quota, xung đột (GVĐD ≠ GVHD) |  | được «include» bởi Phân công GVHD, GVĐD |
| Duyệt vượt quota |  | «extend» Phân công GVHD, GVĐD |
| Ghi nhận QĐ điều chỉnh |  | được «include» bởi Duyệt đơn đổi đề tài / GVHD |

### UC-3 · Thực hiện & đọc duyệt

| Use case | Actor | Quan hệ |
|---|---|---|
| Nộp đề cương, báo cáo 3 mốc | Sinh viên |  |
| Nộp quyển thuyết minh | Sinh viên | «include» Kiểm tra đạo văn (CLC, KT, CNTT) |
| Gửi đơn gia hạn / xin dừng | Sinh viên |  |
| Chấm tiến độ, nhận xét | GVHD |  |
| Đồng ý / không đồng ý cho bảo vệ | GVHD | «include» Bắt buộc ghi lý do |
| Đọc duyệt, cho điểm GVĐD | GVĐD | được «extend» bởi Yêu cầu sửa gấp 1–3 ngày |
| Đọc lại bản sửa | GVĐD |  |
| Thay GVĐD quá hạn | Trưởng Bộ môn |  |
| Duyệt gia hạn / dừng | Trưởng Bộ môn |  |
| Kiểm tra đạo văn (CLC, KT, CNTT) | Phần mềm đạo văn | được «include» bởi Nộp quyển thuyết minh |
| Bắt buộc ghi lý do |  | được «include» bởi Đồng ý / không đồng ý cho bảo vệ |
| Yêu cầu sửa gấp 1–3 ngày |  | «extend» Đọc duyệt, cho điểm GVĐD |

### UC-4 · Hội đồng & bảo vệ

| Use case | Actor | Quan hệ |
|---|---|---|
| Đề xuất Hội đồng | Lãnh đạo Khoa |  |
| Xếp lịch bảo vệ | Giáo vụ | «include» Kiểm tra trùng lịch, phòng |
| Chạy xét điều kiện bảo vệ (K1–K6) | Phòng Đào tạo | «include» Đồng bộ điểm, GPA |
| Ghi nhận QĐ thành lập Hội đồng | Phòng Đào tạo |  |
| Mở / chốt phiên bảo vệ | Thành viên Hội đồng | được «extend» bởi Bảo vệ trực tuyến (đồng ý + ghi hình); «include» Kiểm tra số người có mặt |
| Chấm phiếu điểm | Thành viên Hội đồng | được «extend» bởi Xác nhận chênh lệch điểm |
| Lập biên bản (Thư ký) | Thành viên Hội đồng |  |
| Xem lịch & kết quả xét | Sinh viên |  |
| Gửi đơn hoãn bảo vệ | Sinh viên |  |
| Kiểm tra trùng lịch, phòng |  | được «include» bởi Xếp lịch bảo vệ |
| Đồng bộ điểm, GPA | Hệ thống QL đào tạo | được «include» bởi Chạy xét điều kiện bảo vệ (K1–K6) |
| Bảo vệ trực tuyến (đồng ý + ghi hình) |  | «extend» Mở / chốt phiên bảo vệ |
| Kiểm tra số người có mặt |  | được «include» bởi Mở / chốt phiên bảo vệ |
| Xác nhận chênh lệch điểm |  | «extend» Chấm phiếu điểm |

### UC-5 · Chốt điểm & sau bảo vệ

| Use case | Actor | Quan hệ |
|---|---|---|
| Chốt điểm ĐATN | Phòng Đào tạo | «include» Tính điểm theo RuleSet |
| Chuyển sang xét tốt nghiệp | Phòng Đào tạo | «include» Đẩy kết quả sang hệ thống đào tạo |
| Sửa điểm sau khi chốt | Phòng Đào tạo | «include» Bắt buộc số QĐ + log |
| Xử lý khiếu nại điểm | Phòng Đào tạo, Sinh viên |  |
| Nộp bản chỉnh sửa sau bảo vệ | Sinh viên |  |
| Đăng ký làm lại ĐATN | Sinh viên | «include» Kiểm tra thời gian học tối đa |
| Xác nhận bản cuối | GVHD |  |
| Tiếp nhận, lưu trữ bản cuối | Thư viện |  |
| Tính điểm theo RuleSet |  | được «include» bởi Chốt điểm ĐATN |
| Đẩy kết quả sang hệ thống đào tạo | Hệ thống QL đào tạo | được «include» bởi Chuyển sang xét tốt nghiệp |
| Bắt buộc số QĐ + log |  | được «include» bởi Sửa điểm sau khi chốt |
| Kiểm tra thời gian học tối đa |  | được «include» bởi Đăng ký làm lại ĐATN |

## 4. Câu hỏi còn mở & giá trị mặc định đang dùng

| Mục | Mặc định khi code (để cấu hình được) |
|---|---|
| Phần suy ra từ đặc tả | Tên cột, kiểu dữ liệu, một số bảng phụ (ghi ở ERD-00) và các chuyển trạng thái đánh dấu * ở trang State là đề xuất thiết kế của mình dựa trên đặc tả, không phải nguyên văn đặc tả. Dev/BA nên rà lại. |
| O1 – Trọng số QT/HĐ | **ĐÃ CHỐT (23/11/2026)** – căn cứ QĐ 2006/QĐ-ĐHGTVT: Điểm ĐATN = 0,4 × QT + 0,6 × BV cho toàn trường. `RuleSet UTC-2021.TrongSoQT = 0,40`; bỏ `ThamSoBoMon.TrongSoQT/TrongSoHD` (migration `ChotO1O2TrongSoMotRuleSet` xóa cột). |
| O2 – K66 / một RuleSet | **ĐÃ CHỐT (23/11/2026)** – căn cứ QĐ 2006/QĐ-ĐHGTVT, TT 56/2026 Điều 27: mọi khóa (kể cả K66, K67) áp UTC-2021; bỏ `RuleSetKhoaHoc.CanXacNhan`; `RuleSet UTC-2026.DaVoHieu = 1` (giữ bản ghi và cơ chế RuleSet theo khóa). |
| O3 – Chưa qua TTTN lúc xét bảo vệ | Tạm xử lý như K4 → HOAN_BAO_VE. |
| O4 / O7 / O9 | Học kỳ liền kề trùng nghỉ tạm thời (ThamSoBoMon.DungHanKhiNghiTamThoi) · không nộp bản cuối thì chặn xét TN (tham số bật/tắt) · cảnh báo khi điểm TV chênh ≥ 2,0. |
| O5 / O6 / O8 | Phúc khảo ĐATN: có DonTu, xử lý thủ công · ngưỡng hạ hạng K67+ để tham số (RuleSet.NguongHaHangHocLaiPct) · đồng HD ngoài trường chỉ nhận xét, điểm do GV cơ hữu nhập. |
| O10 – Ngày kết thúc học kỳ & học kỳ hè (CÂU HỎI BA, 23/11/2026) | (a) Xác nhận ngày kết thúc từng học kỳ (đang tạm: HK1 01/09 → 31/01, HK2 01/02 → 30/06, hè 01/07 → 31/08; seed mẫu 2024–2029, môi trường thật PĐT nhập ở «Lịch học kỳ»). (b) Học kỳ hè có tính là «học kỳ liền kề» (D01) không? Đang tạm KHÔNG: HK1 → HK2 cùng năm học; HK2 (và hè) → HK1 năm học sau (`HocKy.KeTiep`). |
| Test biên | Dùng T01–T18 trong đặc tả (mục 11) làm unit test cho P2, P6, P8; đặc biệt T08/T09 (GPA 1,895 vs 1,8949) và T12/T13 (trọng số). |
