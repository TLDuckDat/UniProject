import { HttpClient, type HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { map, type Observable } from 'rxjs';

import { type FileTai, tenFileTuHeader } from '../dot-datn/bang-diem-excel.service';

/**
 * Tải bản scan quyết định về máy (Phần 13.5). Đi qua HttpClient để gắn token; không mở liên kết trực tiếp
 * (trình duyệt không gửi được Bearer token khi mở liên kết).
 */
@Injectable({ providedIn: 'root' })
export class QuyetDinhTepService {
  private readonly http = inject(HttpClient);

  taiBanScan(tepId: number): Observable<FileTai> {
    return this.http
      .get(`/api/v1/tep/${tepId}`, { responseType: 'blob', observe: 'response' })
      .pipe(
        map((res: HttpResponse<Blob>) => ({
          blob: res.body ?? new Blob(),
          tenFile: tenFileTuHeader(res.headers.get('content-disposition')) ?? `ban-scan-${tepId}`,
        })),
      );
  }
}
