import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, shareReplay } from 'rxjs';

import type { GioiHanTaiLenItem } from '../../api/models/gioi-han-tai-len-item';
import { TepDinhKemService } from '../../api/services/tep-dinh-kem.service';
import { LoaiTepTaiLen, loiVuotGioiHan } from './gioi-han-tep';

/**
 * Kiểm kích thước tệp TRƯỚC khi tải lên (Phần 15.4). Giới hạn đọc một lần từ máy chủ và giữ lại.
 * Nếu không đọc được giới hạn thì bỏ qua kiểm ở giao diện (máy chủ vẫn chặn và trả mã lỗi nghiệp vụ).
 */
@Injectable({ providedIn: 'root' })
export class GioiHanTepService {
  private readonly api = inject(TepDinhKemService);
  // shareReplay với resetOnError (mặc định): lỗi tải thì lần sau thử lại, không khóa kết quả lỗi.
  private readonly gioiHan$: Observable<GioiHanTaiLenItem> = this.api
    .tepGioiHan()
    .pipe(shareReplay({ bufferSize: 1, refCount: false }));

  /** Giới hạn hiện hành; trả null nếu không đọc được (không chặn người dùng). */
  gioiHan(): Observable<GioiHanTaiLenItem | null> {
    return this.gioiHan$.pipe(catchError(() => of(null)));
  }

  /** Lỗi tiếng Việt nếu tệp vượt giới hạn của loại; null nếu được phép tải lên. */
  kiemFile(
    tep: { readonly name: string; readonly size: number },
    loai: LoaiTepTaiLen,
  ): Observable<string | null> {
    return this.gioiHan().pipe(map((gh) => (gh ? loiVuotGioiHan(tep, gh, loai) : null)));
  }
}
