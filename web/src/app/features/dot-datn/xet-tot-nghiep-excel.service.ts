import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { FileTai, taiTepXlsx } from './bang-diem-excel.service';

/**
 * Tải danh sách đẩy xét tốt nghiệp (.xlsx, Phần 13.2). Chỉ xuất, không đổi trạng thái hồ sơ.
 * Dùng HttpClient của feature vì bộ sinh OpenAPI không mô tả được phản hồi nhị phân.
 */
@Injectable({ providedIn: 'root' })
export class XetTotNghiepExcelService {
  private readonly http = inject(HttpClient);

  taiDanhSachDayXet(dotId: number): Observable<FileTai> {
    return taiTepXlsx(
      this.http,
      `/api/v1/dot-datn/${dotId}/xet-tot-nghiep/xlsx`,
      `xet-tot-nghiep-dot-${dotId}.xlsx`,
    );
  }

  /** Tải Excel của một lượt đẩy xét (chỉ SV trong lượt). */
  taiLuot(dotId: number, luotId: number): Observable<FileTai> {
    return taiTepXlsx(
      this.http,
      `/api/v1/dot-datn/${dotId}/xet-tot-nghiep/luot/${luotId}/xlsx`,
      `xet-tot-nghiep-dot-${dotId}-luot-${luotId}.xlsx`,
    );
  }
}
