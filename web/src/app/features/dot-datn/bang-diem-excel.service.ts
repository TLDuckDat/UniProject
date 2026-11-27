import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { type FileTai, taiTep } from '../../shared/tep/tai-tep';

export { type FileTai, luuTepVeMay, tenFileTuHeader } from '../../shared/tep/tai-tep';

/**
 * Tải bảng điểm đợt (.xlsx) cho PĐT (Phần 12.8). Dùng HttpClient của feature vì bộ sinh OpenAPI
 * không mô tả được phản hồi nhị phân (sinh ra hàm trả void).
 */
@Injectable({ providedIn: 'root' })
export class BangDiemExcelService {
  private readonly http = inject(HttpClient);

  taiBangDiemDot(dotId: number): Observable<FileTai> {
    return taiTep(
      this.http,
      `/api/v1/dot-datn/${dotId}/bang-diem/xlsx`,
      `bang-diem-dot-${dotId}.xlsx`,
    );
  }
}

/** Giữ tên cũ cho các màn xuất Excel đợt. */
export const taiTepXlsx = taiTep;
