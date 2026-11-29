import {
  coQuaHan,
  ngayHomNay,
  tenLoaiBanQuyen,
  tenLoaiDon,
  tenLoaiQuyetDinh,
  tenTrangThaiLiemChinh,
  tenTrangThaiQuyetDinh,
} from './quan-ly-pdt.helpers';

describe('quản lý PĐT – nhãn và so sánh hạn', () => {
  it('đặt tên tiếng Việt cho loại đơn, trạng thái, loại quyết định và loại bản quyển', () => {
    expect(tenLoaiDon('TamDung')).toBe('Tạm dừng');
    expect(tenLoaiDon('GiaHan')).toBe('Gia hạn mốc');
    expect(tenLoaiDon('XinDung')).toBe('Xin dừng ĐATN');
    expect(tenLoaiDon('DoiGVHD')).toBe('Đổi GVHD');
    expect(tenTrangThaiLiemChinh('DangXuLy')).toBe('Đang xử lý');
    expect(tenTrangThaiLiemChinh('DaKetLuan')).toBe('Đã kết luận');
    expect(tenLoaiQuyetDinh('ThanhLapHD')).toBe('Thành lập HĐ');
    expect(tenLoaiBanQuyen('BanCuoi')).toBe('Bản cuối');
  });

  it('quá hạn khi hạn trước hôm nay, không quá hạn khi bằng hoặc sau, không có hạn thì không quá hạn', () => {
    expect(coQuaHan('2026-11-17', '2026-11-18')).toBe(true);
    expect(coQuaHan('2026-11-18', '2026-11-18')).toBe(false);
    expect(coQuaHan('2026-11-19', '2026-11-18')).toBe(false);
    expect(coQuaHan(null, '2026-11-18')).toBe(false);
    expect(coQuaHan(undefined, '2026-11-18')).toBe(false);
  });

  it('ngày hôm nay có dạng yyyy-mm-dd với số có hai chữ số', () => {
    expect(ngayHomNay(new Date(2026, 0, 5))).toBe('2026-01-05');
  });
});

describe('quyết định – trạng thái nháp và ban hành (P2.1c)', () => {
  it('nhãn: nháp và ban hành', () => {
    expect(tenTrangThaiQuyetDinh('Nhap')).toBe('Nháp');
    expect(tenTrangThaiQuyetDinh('BanHanh')).toBe('Ban hành');
  });
});
