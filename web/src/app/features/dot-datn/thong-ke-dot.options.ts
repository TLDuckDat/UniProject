import type { EChartsCoreOption } from 'echarts/core';

import type { ThongKeDotItem } from '../../api/models/thong-ke-dot-item';
import type { ThongKeNhomItem } from '../../api/models/thong-ke-nhom-item';

const TEN_TRANG_THAI: Record<string, string> = {
  CHO_XET: 'Chờ xét',
  KHONG_DU_DK: 'Không đủ ĐK',
  KHONG_DU_DK_CHUYEN_THAY_THE: 'Không đủ ĐK (thay thế)',
  DA_GIAO: 'Đã giao',
  DANG_THUC_HIEN: 'Đang thực hiện',
  TAM_DUNG: 'Tạm dừng',
  RUT: 'Rút',
  DA_NOP_QUYEN: 'Đã nộp quyển',
  YEU_CAU_CHINH_SUA: 'Yêu cầu chỉnh sửa',
  DUOC_BAO_VE: 'Được bảo vệ',
  HOAN_BAO_VE: 'Hoãn bảo vệ',
  PHAI_LAM_LAI: 'Phải làm lại',
  DA_BAO_VE: 'Đã bảo vệ',
  DAT: 'Đạt',
  KHONG_DAT: 'Không đạt',
  CHO_BAN_CUOI: 'Chờ bản cuối',
  HOAN_TAT: 'Hoàn tất',
};

/** Tên trạng thái hiển thị tiếng Việt; mã lạ thì giữ nguyên. */
export function tenTrangThaiSv(ma: string): string {
  return TEN_TRANG_THAI[ma] ?? ma;
}

/** Ba số liệu đầu trang: tổng, đạt, hoãn/làm lại (không đủ điều kiện được tính riêng trong biểu đồ). */
export interface ChiSoTongQuan {
  readonly tong: number;
  readonly dat: number;
  readonly hoanOrLamLai: number;
  readonly khongDuDieuKien: number;
}

export function chiSoTongQuan(tk: ThongKeDotItem): ChiSoTongQuan {
  return {
    tong: tk.tongSinhVien,
    dat: tk.soDat,
    hoanOrLamLai: tk.soHoanBaoVe + tk.soLamLai,
    khongDuDieuKien: tk.soKhongDuDieuKien,
  };
}

/** Cột ngang: số SV theo trạng thái (mã trạng thái đã đổi sang tiếng Việt). */
export function optionTheoTrangThai(nhom: readonly ThongKeNhomItem[]): EChartsCoreOption {
  const nhan = nhom.map((x) => tenTrangThaiSv(x.nhom));
  return {
    tooltip: { trigger: 'axis' },
    grid: { left: 8, right: 16, top: 16, bottom: 8, containLabel: true },
    xAxis: { type: 'value', minInterval: 1 },
    yAxis: { type: 'category', data: nhan, inverse: true },
    series: [{ type: 'bar', name: 'Số SV', data: nhom.map((x) => x.soLuong) }],
  };
}

/** Tròn: phân bố điểm chữ của hồ sơ đã chốt. */
export function optionPhanBoDiem(nhom: readonly ThongKeNhomItem[]): EChartsCoreOption {
  return {
    tooltip: { trigger: 'item' },
    legend: { bottom: 0 },
    series: [
      {
        type: 'pie',
        radius: ['40%', '65%'],
        data: nhom.map((x) => ({ name: x.nhom, value: x.soLuong })),
      },
    ],
  };
}

/** Cột: số SV theo cơ sở (HN và UTC2). */
export function optionTheoCoSo(nhom: readonly ThongKeNhomItem[]): EChartsCoreOption {
  return {
    tooltip: { trigger: 'axis' },
    grid: { left: 8, right: 16, top: 16, bottom: 8, containLabel: true },
    xAxis: { type: 'category', data: nhom.map((x) => x.nhom) },
    yAxis: { type: 'value', minInterval: 1 },
    series: [{ type: 'bar', name: 'Số SV', data: nhom.map((x) => x.soLuong) }],
  };
}
