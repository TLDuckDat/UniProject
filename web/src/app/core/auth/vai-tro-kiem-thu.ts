import type { PhamViResponse } from '../../api/models/pham-vi-response';

/** Vai trò có thể đóng vai (không gồm Quản trị) – kèm mô tả để Quản trị biết mình đang kiểm gì. */
export const VAI_TRO_KIEM_THU: readonly { ma: string; ten: string; icon: string; moTa: string }[] =
  [
    {
      ma: 'PhongDaoTao',
      ten: 'Phòng Đào tạo',
      icon: 'vai-tro-pdt',
      moTa: 'Mở đợt, xét điều kiện, quyết định, chốt điểm, lịch học kỳ',
    },
    {
      ma: 'LanhDaoKhoa',
      ten: 'Lãnh đạo Khoa',
      icon: 'vai-tro-khoa',
      moTa: 'Đề xuất, sửa Hội đồng nháp trong khoa',
    },
    {
      ma: 'TruongBoMon',
      ten: 'Trưởng bộ môn',
      icon: 'vai-tro-bo-mon',
      moTa: 'Duyệt đề tài, phân công GVHD/GVĐD, xử lý đơn',
    },
    {
      ma: 'GiaoVu',
      ten: 'Giáo vụ',
      icon: 'vai-tro-giao-vu',
      moTa: 'Xếp lịch bảo vệ, phòng, mở phiên',
    },
    {
      ma: 'GiangVien',
      ten: 'Giảng viên',
      icon: 'vai-tro-giang-vien',
      moTa: 'Hướng dẫn, đọc duyệt quyển, chấm phiếu',
    },
    {
      ma: 'SinhVien',
      ten: 'Sinh viên',
      icon: 'vai-tro-sinh-vien',
      moTa: 'Hồ sơ của tôi, nộp quyển, bản cuối, làm lại',
    },
    { ma: 'ThuVien', ten: 'Thư viện', icon: 'vai-tro-thu-vien', moTa: 'Tiếp nhận bản cuối' },
  ];

/** Một dòng phạm vi dễ đọc: «Giáo vụ · HN / Khoa Công trình». */
export function moTaPhamVi(p: PhamViResponse): string {
  const noi = [p.maCoSo, p.tenKhoa, p.tenBoMon].filter((x): x is string => !!x);
  return noi.length > 0 ? `${p.tenVaiTro} · ${noi.join(' / ')}` : p.tenVaiTro;
}
