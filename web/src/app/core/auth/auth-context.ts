import { HttpContextToken } from '@angular/common/http';

/**
 * Gửi request bằng token chỉ định (vd. token Quản trị khi đang đóng vai) thay cho token phiên; không tự refresh khi 401.
 * Cũng dùng cho request phát ra TRONG lúc làm mới phiên (đóng vai lại) để không tự chờ chính lần làm mới đó.
 */
export const DUNG_TOKEN = new HttpContextToken<string | null>(() => null);
