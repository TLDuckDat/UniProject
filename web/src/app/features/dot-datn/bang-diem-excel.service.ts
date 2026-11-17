import { HttpClient, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, map } from 'rxjs';

export interface FileTai {
  readonly blob: Blob;
  readonly tenFile: string;
}

/**
 * Tải bảng điểm đợt (.xlsx) cho PĐT (Phần 12.8). Dùng HttpClient của feature vì bộ sinh OpenAPI
 * không mô tả được phản hồi nhị phân (sinh ra hàm trả void).
 */
@Injectable({ providedIn: 'root' })
export class BangDiemExcelService {
  private readonly http = inject(HttpClient);

  taiBangDiemDot(dotId: number): Observable<FileTai> {
    return taiTepXlsx(
      this.http,
      `/api/v1/dot-datn/${dotId}/bang-diem/xlsx`,
      `bang-diem-dot-${dotId}.xlsx`,
    );
  }
}

/** Tải một tệp .xlsx dạng blob; tên tệp lấy từ header, thiếu thì dùng `tenMacDinh`. Dùng chung cho các màn xuất Excel đợt. */
export function taiTepXlsx(http: HttpClient, url: string, tenMacDinh: string): Observable<FileTai> {
  return http.get(url, { responseType: 'blob', observe: 'response' }).pipe(
    map((res: HttpResponse<Blob>) => ({
      blob: res.body ?? new Blob([]),
      tenFile: tenFileTuHeader(res.headers.get('content-disposition')) ?? tenMacDinh,
    })),
  );
}

/** Lấy tên tệp từ header Content-Disposition (filename hoặc filename*=UTF-8''...). Không có thì trả null. */
export function tenFileTuHeader(header: string | null): string | null {
  if (!header) return null;
  const utf8 = /filename\*=UTF-8''([^;]+)/i.exec(header);
  if (utf8) return decodeURIComponent(utf8[1].trim().replace(/"/g, ''));
  const thuong = /filename="?([^";]+)"?/i.exec(header);
  return thuong ? thuong[1].trim() : null;
}

/** Lưu tệp về máy bằng liên kết tạm (không lưu trữ phía trình duyệt). */
export function luuTepVeMay(tep: FileTai): void {
  const url = URL.createObjectURL(tep.blob);
  const a = document.createElement('a');
  a.href = url;
  a.download = tep.tenFile;
  a.click();
  URL.revokeObjectURL(url);
}
