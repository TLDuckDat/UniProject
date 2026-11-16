import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiConfiguration } from '../../api/api-configuration';

/**
 * Tải file PDF lịch bảo vệ theo Hội đồng. Endpoint trả application/pdf (không phải JSON), nên dùng HttpClient với
 * responseType 'blob' thay vì client sinh từ OpenAPI.
 */
@Injectable({ providedIn: 'root' })
export class LichBaoVeTaiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(ApiConfiguration);

  taiPdfHoiDong(hoiDongId: number): Observable<Blob> {
    return this.http.get(`${this.config.rootUrl}/api/v1/hoi-dong/${hoiDongId}/lich-bao-ve/pdf`, {
      responseType: 'blob',
    });
  }
}
