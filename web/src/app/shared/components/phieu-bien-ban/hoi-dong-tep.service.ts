import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { type FileTai, taiTep } from '../../tep/tai-tep';

/**
 * PDF của Hội đồng: biên bản một buổi bảo vệ (thành viên Hội đồng của buổi) và lịch theo Hội đồng.
 * Dùng HttpClient vì bộ sinh OpenAPI không mô tả được phản hồi nhị phân. Server kiểm quyền, lỗi trả ProblemDetails.
 */
@Injectable({ providedIn: 'root' })
export class HoiDongTepService {
  private readonly http = inject(HttpClient);

  taiBienBanPdf(lichBaoVeId: number): Observable<FileTai> {
    return taiTep(
      this.http,
      `/api/v1/lich-bao-ve/${lichBaoVeId}/bien-ban/pdf`,
      `bien-ban-${lichBaoVeId}.pdf`,
    );
  }

  taiLichHoiDongPdf(hoiDongId: number): Observable<FileTai> {
    return taiTep(
      this.http,
      `/api/v1/hoi-dong/${hoiDongId}/lich-bao-ve/pdf`,
      `lich-hoi-dong-${hoiDongId}.pdf`,
    );
  }
}
