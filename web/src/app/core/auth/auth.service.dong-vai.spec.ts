import { HttpContext } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { firstValueFrom, of, throwError } from 'rxjs';

import type { NguoiDungResponse, TokenResponse } from '../../api/models';
import { ChuyenVaiTroService, XacThucService } from '../../api/services';
import { DUNG_TOKEN } from './auth-context';
import { AuthService, DONG_VAI_KEY } from './auth.service';
import { Quyen } from './quyen';

function nguoiDung(tenDangNhap: string, quyen: string[] = []): NguoiDungResponse {
  return { id: tenDangNhap.length, tenDangNhap, vaiTro: [], quyen, coSoDuocPhep: [] };
}

function token(ten: string, quyen: string[] = []): TokenResponse {
  return {
    accessToken: `tok-${ten}`,
    hetHanLuc: new Date(Date.now() + 15 * 60_000).toISOString(),
    nguoiDung: nguoiDung(ten, quyen),
  };
}

const TEN_THEO_ID: Record<number, string> = { 5: 'giaovu.ct', 7: 'gv001' };

/**
 * Chuyển vai trò phía client: giữ Quản trị gốc; đổi thẳng từ vai này sang vai khác (kết thúc vai cũ trước);
 * mã tài khoản đang đóng vai lưu ở sessionStorage → làm mới phiên (tải lại trang, token hết hạn) đóng vai lại.
 */
describe('AuthService – đóng vai', () => {
  let goi: string[];
  let batDauLoi: boolean;
  let lamMoiGoi: number;

  beforeEach(() => {
    sessionStorage.clear();
    goi = [];
    batDauLoi = false;
    lamMoiGoi = 0;
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'dang-nhap', children: [] }]),
        {
          provide: XacThucService,
          useValue: {
            dangNhap: () => of(token('admin', [Quyen.HeThongChuyenVaiTro])),
            lamMoi: () => {
              lamMoiGoi++;
              goi.push('lamMoi');
              return of(token('admin', [Quyen.HeThongChuyenVaiTro]));
            },
          },
        },
        {
          provide: ChuyenVaiTroService,
          useValue: {
            chuyenVaiTroBatDau: (p: { body: { taiKhoanId: number } }, ctx?: HttpContext) => {
              goi.push(`batDau:${p.body.taiKhoanId}:${ctx?.get(DUNG_TOKEN) ?? 'phien'}`);
              return batDauLoi
                ? throwError(() => new Error('khóa'))
                : of(token(TEN_THEO_ID[p.body.taiKhoanId] ?? 'khac'));
            },
            chuyenVaiTroKetThuc: () => {
              goi.push('ketThuc');
              return of(undefined);
            },
          },
        },
      ],
    });
  });

  async function dangNhapAdmin(): Promise<AuthService> {
    const auth = TestBed.inject(AuthService);
    await firstValueFrom(auth.dangNhap('admin', 'x'));
    return auth;
  }

  it('đóng vai: token và người dùng là tài khoản đích, nhớ Quản trị gốc, lưu mã ở sessionStorage', async () => {
    const auth = await dangNhapAdmin();
    await firstValueFrom(auth.batDauDongVai(5));
    expect(auth.token).toBe('tok-giaovu.ct');
    expect(auth.nguoiDung()?.tenDangNhap).toBe('giaovu.ct');
    expect(auth.dongVai()?.quanTri.tenDangNhap).toBe('admin');
    expect(auth.dongVai()?.taiKhoanId).toBe(5);
    expect(sessionStorage.getItem(DONG_VAI_KEY)).toBe('5');
  });

  it('quay về: gọi kết thúc (ghi nhật ký) rồi làm mới phiên → Quản trị, xóa mã đã lưu', async () => {
    const auth = await dangNhapAdmin();
    await firstValueFrom(auth.batDauDongVai(5));
    await firstValueFrom(auth.quayVeQuanTri());
    expect(goi).toEqual(['batDau:5:phien', 'ketThuc', 'lamMoi']);
    expect(auth.dongVai()).toBeNull();
    expect(auth.nguoiDung()?.tenDangNhap).toBe('admin');
    expect(auth.token).toBe('tok-admin');
    expect(sessionStorage.getItem(DONG_VAI_KEY)).toBeNull();
  });

  it('đổi thẳng sang vai khác: kết thúc vai cũ, về Quản trị, rồi mới đóng vai mới', async () => {
    const auth = await dangNhapAdmin();
    await firstValueFrom(auth.batDauDongVai(5));
    await firstValueFrom(auth.batDauDongVai(7));
    expect(goi).toEqual(['batDau:5:phien', 'ketThuc', 'lamMoi', 'batDau:7:phien']);
    expect(auth.nguoiDung()?.tenDangNhap).toBe('gv001');
    expect(auth.dongVai()?.quanTri.tenDangNhap).toBe('admin');
    expect(sessionStorage.getItem(DONG_VAI_KEY)).toBe('7');
  });

  it('token đóng vai hết hạn → làm mới phiên rồi đóng vai lại bằng token Quản trị vừa nhận', async () => {
    const auth = await dangNhapAdmin();
    await firstValueFrom(auth.batDauDongVai(5));
    const tokenMoi = await firstValueFrom(auth.lamMoiToken());
    expect(goi).toEqual(['batDau:5:phien', 'lamMoi', 'batDau:5:tok-admin']);
    expect(tokenMoi).toBe('tok-giaovu.ct');
    expect(auth.nguoiDung()?.tenDangNhap).toBe('giaovu.ct');
    expect(auth.dongVai()?.quanTri.tenDangNhap).toBe('admin');
  });

  it('tải lại trang khi đang đóng vai (mã còn trong sessionStorage) → khôi phục đúng vai', async () => {
    sessionStorage.setItem(DONG_VAI_KEY, '7');
    const auth = TestBed.inject(AuthService);
    await auth.khoiPhucPhien();
    expect(auth.nguoiDung()?.tenDangNhap).toBe('gv001');
    expect(auth.dongVai()?.taiKhoanId).toBe(7);
  });

  it('đóng vai lại thất bại (tài khoản bị khóa…) → ở lại phiên Quản trị, xóa mã đã lưu', async () => {
    sessionStorage.setItem(DONG_VAI_KEY, '7');
    batDauLoi = true;
    const auth = TestBed.inject(AuthService);
    await auth.khoiPhucPhien();
    expect(auth.nguoiDung()?.tenDangNhap).toBe('admin');
    expect(auth.dongVai()).toBeNull();
    expect(sessionStorage.getItem(DONG_VAI_KEY)).toBeNull();
  });

  it('token Quản trị để tra cứu: không đóng vai → null; đang đóng vai → token Quản trị gốc, không gọi làm mới', async () => {
    const auth = await dangNhapAdmin();
    expect(await firstValueFrom(auth.layTokenQuanTri())).toBeNull();
    await firstValueFrom(auth.batDauDongVai(5));
    expect(await firstValueFrom(auth.layTokenQuanTri())).toBe('tok-admin');
    expect(lamMoiGoi).toBe(0);
    expect(auth.token).toBe('tok-giaovu.ct');
  });

  it('đăng xuất xóa mã đóng vai đã lưu', async () => {
    const auth = await dangNhapAdmin();
    await firstValueFrom(auth.batDauDongVai(5));
    auth.hetPhien(false);
    expect(sessionStorage.getItem(DONG_VAI_KEY)).toBeNull();
    expect(auth.dongVai()).toBeNull();
  });
});
