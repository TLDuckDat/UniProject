import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { FileTai, taiTepXlsx } from './bang-diem-excel.service';

/** Bốn báo cáo Excel theo đợt của PĐT (Phần 14.3). */
export type LoaiBaoCao = 'xet-giao' | 'phan-cong' | 'lich-bao-ve' | 'hoan-lam-lai';

export const NHAN_BAO_CAO: Record<LoaiBaoCao, string> = {
  'xet-giao': 'Kết quả xét giao',
  'phan-cong': 'Phân công',
  'lich-bao-ve': 'Lịch bảo vệ',
  'hoan-lam-lai': 'Hoãn / làm lại',
};

/** Tải báo cáo .xlsx theo đợt (phạm vi do máy chủ kiểm). Dùng HttpClient của feature: bộ sinh OpenAPI không đọc được tệp nhị phân. */
@Injectable({ providedIn: 'root' })
export class BaoCaoExcelService {
  private readonly http = inject(HttpClient);

  taiBaoCao(dotId: number, loai: LoaiBaoCao): Observable<FileTai> {
    return taiTepXlsx(
      this.http,
      `/api/v1/dot-datn/${dotId}/bao-cao/${loai}/xlsx`,
      `bao-cao-${loai}-dot-${dotId}.xlsx`,
    );
  }
}
