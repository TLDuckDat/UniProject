import type { ThongKeDotItem } from '../../api/models/thong-ke-dot-item';
import {
  chiSoTongQuan,
  optionPhanBoDiem,
  optionTheoCoSo,
  optionTheoTrangThai,
  tenTrangThaiSv,
} from './thong-ke-dot.options';

const tk: ThongKeDotItem = {
  phanBoDiemChu: [
    { nhom: 'A', soLuong: 3 },
    { nhom: 'B+', soLuong: 2 },
  ],
  soDat: 5,
  soHoanBaoVe: 1,
  soKhongDat: 0,
  soKhongDuDieuKien: 2,
  soLamLai: 1,
  theoCoSo: [
    { nhom: 'HN', soLuong: 6 },
    { nhom: 'HCM', soLuong: 2 },
  ],
  theoTrangThai: [
    { nhom: 'CHO_XET', soLuong: 4 },
    { nhom: 'DAT', soLuong: 5 },
  ],
  tongSinhVien: 8,
};

describe('thống kê đợt – biểu đồ và chỉ số', () => {
  it('đổi mã trạng thái sang tiếng Việt, mã lạ giữ nguyên', () => {
    expect(tenTrangThaiSv('CHO_XET')).toBe('Chờ xét');
    expect(tenTrangThaiSv('DAT')).toBe('Đạt');
    expect(tenTrangThaiSv('MA_LA')).toBe('MA_LA');
  });

  it('chỉ số đầu trang gộp hoãn và làm lại', () => {
    expect(chiSoTongQuan(tk)).toEqual({ tong: 8, dat: 5, hoanOrLamLai: 2, khongDuDieuKien: 2 });
  });

  it('cột theo trạng thái: nhãn tiếng Việt và giá trị đúng thứ tự', () => {
    const option = optionTheoTrangThai(tk.theoTrangThai) as {
      yAxis: { data: string[] };
      series: { data: number[] }[];
    };
    expect(option.yAxis.data).toEqual(['Chờ xét', 'Đạt']);
    expect(option.series[0].data).toEqual([4, 5]);
  });

  it('tròn phân bố điểm: mỗi nhóm là một lát với đúng giá trị', () => {
    const option = optionPhanBoDiem(tk.phanBoDiemChu) as {
      series: { data: { name: string; value: number }[] }[];
    };
    expect(option.series[0].data).toEqual([
      { name: 'A', value: 3 },
      { name: 'B+', value: 2 },
    ]);
  });

  it('cột theo cơ sở giữ nhãn HN và HCM', () => {
    const option = optionTheoCoSo(tk.theoCoSo) as {
      xAxis: { data: string[] };
      series: { data: number[] }[];
    };
    expect(option.xAxis.data).toEqual(['HN', 'HCM']);
    expect(option.series[0].data).toEqual([6, 2]);
  });
});
