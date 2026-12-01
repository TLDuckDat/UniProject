import { HttpContext } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  catchError,
  finalize,
  firstValueFrom,
  map,
  Observable,
  of,
  shareReplay,
  switchMap,
  tap,
  throwError,
} from 'rxjs';

import { CoSoResponse, NguoiDungResponse, TokenResponse } from '../../api/models';
import { ChuyenVaiTroService, XacThucService } from '../../api/services';
import { SKIP_ERROR_MESSAGE } from '../http/problem-details.interceptor';
import { DUNG_TOKEN } from './auth-context';
import { Quyen } from './quyen';

const COSO_KEY = 'upm.coSoDangLamViec';
/** Mã tài khoản đang đóng vai (sessionStorage: theo tab, mất khi đóng tab). Chỉ lưu MÃ, không lưu token. */
export const DONG_VAI_KEY = 'upm.dongVai';
/** Token Quản trị còn dưới khoảng này thì lấy mới trước khi dùng. */
const DU_PHONG_HET_HAN_MS = 30_000;

/**
 * Phiên đăng nhập phía client.
 * - Access token chỉ giữ TRONG BỘ NHỚ (biến private) – không localStorage/sessionStorage → script lạ (XSS) khó lấy.
 * - Refresh token nằm trong cookie HttpOnly do server đặt (Path=/api/v1/auth, SameSite=Strict) – JS không đọc được.
 * - Tải lại trang: gọi /auth/refresh (cookie tự gửi) để khôi phục phiên.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(XacThucService);
  private readonly router = inject(Router);
  private readonly chuyenVaiTroApi = inject(ChuyenVaiTroService);

  private accessToken: string | null = null;
  private hetHanLuc: string | null = null;
  private dangLamMoi$: Observable<string> | null = null;

  private readonly _nguoiDung = signal<NguoiDungResponse | null>(null);
  private readonly _coSoChonId = signal<number | null>(docCoSoDaLuu());
  /** Quản trị đang đóng vai tài khoản khác (chuyển vai trò để kiểm thử): lưu Quản trị gốc để hiện banner «Quay về». */
  private readonly _dongVai = signal<{ quanTri: NguoiDungResponse; taiKhoanId: number } | null>(
    null,
  );
  /** Token của Quản trị gốc khi đang đóng vai – chỉ trong bộ nhớ, dùng tra danh sách tài khoản để đổi vai. */
  private tokenQuanTri: { token: string; hetHan: number } | null = null;

  readonly nguoiDung = this._nguoiDung.asReadonly();
  readonly dongVai = this._dongVai.asReadonly();
  readonly daDangNhap = computed(() => this._nguoiDung() !== null);
  readonly quyen = computed(() => new Set(this._nguoiDung()?.quyen ?? []));
  readonly coSoDuocPhep = computed<CoSoResponse[]>(() => this._nguoiDung()?.coSoDuocPhep ?? []);

  /** Cơ sở đang làm việc: lựa chọn đã lưu nếu còn hợp lệ, nếu không thì cơ sở đầu tiên được phép. */
  readonly coSoDangLamViec = computed<CoSoResponse | null>(() => {
    const ds = this.coSoDuocPhep();
    return ds.find((c) => c.id === this._coSoChonId()) ?? ds[0] ?? null;
  });

  get token(): string | null {
    return this.accessToken;
  }

  get dangLamMoiToken(): boolean {
    return this.dangLamMoi$ !== null;
  }

  coQuyen(...quyen: string[]): boolean {
    const co = this.quyen();
    return quyen.some((q) => co.has(q));
  }

  coVaiTro(...maVaiTro: string[]): boolean {
    return (this._nguoiDung()?.vaiTro ?? []).some((v) => maVaiTro.includes(v.maVaiTro));
  }

  dangNhap(tenDangNhap: string, matKhau: string): Observable<void> {
    return this.api
      .dangNhap({ body: { tenDangNhap, matKhau } })
      .pipe(map((res) => this.nhanToken(res)));
  }

  /**
   * Lấy access token mới bằng refresh token (cookie). Nhiều request 401 cùng lúc dùng chung MỘT lần gọi
   * (shareReplay) – không refresh trùng.
   *
   * Cookie refresh luôn là của Quản trị (đóng vai không cấp refresh). Nếu tab đang đóng vai (mã lưu ở sessionStorage)
   * thì đóng vai lại ngay: tải lại trang hoặc token đóng vai hết hạn không đẩy Quản trị về phiên của mình.
   * Đóng vai lại thất bại (tài khoản bị khóa, chức năng tắt…) → ở lại phiên Quản trị.
   */
  lamMoiToken(): Observable<string> {
    this.dangLamMoi$ ??= this.api
      .lamMoi(undefined, new HttpContext().set(SKIP_ERROR_MESSAGE, true))
      .pipe(
        switchMap((res) => {
          this._dongVai.set(null);
          this.tokenQuanTri = null;
          this.nhanToken(res);
          const id = docDongVaiDaLuu();
          if (id === null || !this.coQuyen(Quyen.HeThongChuyenVaiTro)) {
            luuDongVai(null);
            return of(res.accessToken);
          }
          return this.goiBatDau(id, res).pipe(
            map(() => this.accessToken ?? res.accessToken),
            catchError(() => {
              luuDongVai(null);
              return of(res.accessToken);
            }),
          );
        }),
        catchError((err: unknown) => {
          this.xoaPhien();
          return throwError(() => err);
        }),
        finalize(() => (this.dangLamMoi$ = null)),
        shareReplay({ bufferSize: 1, refCount: false }),
      );
    return this.dangLamMoi$;
  }

  /** Gọi khi khởi động app: thử khôi phục phiên từ cookie refresh; không có phiên thì bỏ qua. */
  async khoiPhucPhien(): Promise<void> {
    try {
      await firstValueFrom(this.lamMoiToken());
    } catch {
      // Chưa đăng nhập hoặc phiên hết hạn – guard sẽ chuyển tới trang đăng nhập.
    }
  }

  dangXuat(): Observable<void> {
    return this.api.dangXuat(undefined, new HttpContext().set(SKIP_ERROR_MESSAGE, true)).pipe(
      catchError(() => [undefined]),
      tap(() => this.hetPhien(false)),
      map(() => undefined),
    );
  }

  /** Phiên không còn hợp lệ: xóa trạng thái và về trang đăng nhập (giữ đường dẫn để quay lại). */
  hetPhien(giuDuongDan = true): void {
    this.xoaPhien();
    const url = giuDuongDan ? this.router.url : undefined;
    const returnUrl =
      url && url !== '/' && !url.startsWith('/403') && !url.startsWith('/dang-nhap')
        ? url
        : undefined;
    void this.router.navigate(['/dang-nhap'], {
      queryParams: returnUrl ? { returnUrl } : {},
    });
  }

  /**
   * Quản trị đóng vai một tài khoản (máy chủ cấp access token ngắn hạn của tài khoản đó, không đổi cookie phiên).
   * Token chỉ trong bộ nhớ; mã tài khoản lưu ở sessionStorage để tải lại trang vẫn đóng vai tiếp (xem `lamMoiToken`).
   * Đang đóng vai tài khoản khác → kết thúc vai cũ (ghi nhật ký) rồi mới đóng vai mới: máy chủ không cho đóng vai lồng.
   */
  batDauDongVai(taiKhoanId: number): Observable<void> {
    if (!this._nguoiDung()) return throwError(() => new Error('Chưa đăng nhập.'));
    const truoc$ = this._dongVai() ? this.quayVeQuanTri() : of(undefined);
    return truoc$.pipe(switchMap(() => this.goiBatDau(taiKhoanId)));
  }

  /** Kết thúc đóng vai (máy chủ ghi AuditLog) rồi làm mới phiên bằng cookie của Quản trị. */
  quayVeQuanTri(): Observable<void> {
    const dv = this._dongVai();
    const t = this.tokenQuanTri;
    luuDongVai(null);
    return this.chuyenVaiTroApi
      .chuyenVaiTroKetThuc(undefined, new HttpContext().set(SKIP_ERROR_MESSAGE, true))
      .pipe(
        catchError(() => of(undefined)),
        switchMap(() =>
          this.lamMoiToken().pipe(
            catchError((err: unknown) => {
              if (dv && t && t.hetHan - Date.now() > DU_PHONG_HET_HAN_MS) {
                this._dongVai.set(null);
                this.tokenQuanTri = null;
                this.accessToken = t.token;
                this.hetHanLuc = new Date(t.hetHan).toISOString();
                this._nguoiDung.set(dv.quanTri);
                return of(t.token);
              }
              return throwError(() => err);
            }),
          ),
        ),
        map(() => undefined),
      );
  }

  /**
   * Token của Quản trị để tra danh sách tài khoản khi đang đóng vai (token đóng vai không có quyền tra).
   * Không đóng vai → null (request dùng token phiên). Token sắp hết hạn → lấy mới bằng cookie refresh nhưng KHÔNG áp
   * vào phiên (vẫn đóng vai).
   */
  layTokenQuanTri(): Observable<string | null> {
    if (!this._dongVai()) return of(null);
    const t = this.tokenQuanTri;
    if (t && t.hetHan - Date.now() > DU_PHONG_HET_HAN_MS) return of(t.token);
    return this.api.lamMoi(undefined, new HttpContext().set(SKIP_ERROR_MESSAGE, true)).pipe(
      map((res) => {
        this.tokenQuanTri = { token: res.accessToken, hetHan: Date.parse(res.hetHanLuc) };
        return res.accessToken;
      }),
    );
  }

  chonCoSo(coSoId: number): void {
    this._coSoChonId.set(coSoId);
    try {
      localStorage.setItem(COSO_KEY, String(coSoId)); // chỉ là tùy chọn giao diện, không nhạy cảm
    } catch {
      // trình duyệt chặn storage – bỏ qua
    }
  }

  /** Cập nhật lại thông tin người dùng hiện tại sau khi sửa hồ sơ cá nhân. */
  capNhatNguoiDung(nguoiDung: NguoiDungResponse): void {
    this._nguoiDung.set(nguoiDung);
  }

  /**
   * Gọi máy chủ bắt đầu đóng vai. `quanTriRes` có khi gọi trong lúc làm mới phiên: gửi thẳng bằng token Quản trị vừa nhận
   * (không qua hàng chờ làm mới của interceptor – nếu không sẽ tự chờ chính mình) và không hiện thông báo lỗi.
   */
  private goiBatDau(taiKhoanId: number, quanTriRes?: TokenResponse): Observable<void> {
    const quanTri = this._nguoiDung();
    if (!quanTri) return throwError(() => new Error('Chưa đăng nhập.'));
    const tokenQuanTri = quanTriRes?.accessToken ?? this.accessToken;
    const hetHanQuanTri = Date.parse(quanTriRes?.hetHanLuc ?? this.hetHanLuc ?? '');
    const context = quanTriRes
      ? new HttpContext().set(DUNG_TOKEN, quanTriRes.accessToken).set(SKIP_ERROR_MESSAGE, true)
      : undefined;
    return this.chuyenVaiTroApi.chuyenVaiTroBatDau({ body: { taiKhoanId } }, context).pipe(
      map((res) => {
        this.tokenQuanTri =
          tokenQuanTri && Number.isFinite(hetHanQuanTri)
            ? { token: tokenQuanTri, hetHan: hetHanQuanTri }
            : null;
        this._dongVai.set({ quanTri, taiKhoanId });
        this.nhanToken(res);
        luuDongVai(taiKhoanId);
      }),
    );
  }

  private nhanToken(res: TokenResponse): void {
    this.accessToken = res.accessToken;
    this.hetHanLuc = res.hetHanLuc;
    this._nguoiDung.set(res.nguoiDung);
  }

  private xoaPhien(): void {
    this.accessToken = null;
    this.hetHanLuc = null;
    this.tokenQuanTri = null;
    luuDongVai(null);
    this._dongVai.set(null);
    this._nguoiDung.set(null);
  }
}

function docCoSoDaLuu(): number | null {
  try {
    const v = Number(localStorage.getItem(COSO_KEY));
    return Number.isFinite(v) && v > 0 ? v : null;
  } catch {
    return null;
  }
}

function docDongVaiDaLuu(): number | null {
  try {
    const v = Number(sessionStorage.getItem(DONG_VAI_KEY));
    return Number.isInteger(v) && v > 0 ? v : null;
  } catch {
    return null;
  }
}

function luuDongVai(taiKhoanId: number | null): void {
  try {
    if (taiKhoanId === null) sessionStorage.removeItem(DONG_VAI_KEY);
    else sessionStorage.setItem(DONG_VAI_KEY, String(taiKhoanId));
  } catch {
    // trình duyệt chặn storage – đóng vai vẫn chạy, chỉ không giữ được qua lần tải lại trang
  }
}
