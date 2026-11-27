import { HttpClient, HttpResponse } from '@angular/common/http';
import { Observable, map } from 'rxjs';

export interface FileTai {
  readonly blob: Blob;
  readonly tenFile: string;
}

/**
 * Tải một tệp (xlsx, pdf…) dạng blob qua HttpClient – bộ sinh OpenAPI không mô tả được phản hồi nhị phân (sinh hàm trả void).
 * Tên tệp lấy từ header Content-Disposition, thiếu thì dùng `tenMacDinh`.
 */
export function taiTep(http: HttpClient, url: string, tenMacDinh: string): Observable<FileTai> {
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
