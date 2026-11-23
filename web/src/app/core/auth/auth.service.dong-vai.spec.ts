import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { firstValueFrom, of } from 'rxjs';

import type { NguoiDungResponse, TokenResponse } from '../../api/models';
import { ChuyenVaiTroService, XacThucService } from '../../api/services';
import { AuthService } from './auth.service';

function nguoiDung(tenDangNhap: string): NguoiDungResponse {
  return { id: tenDangNhap.length, tenDangNhap, vaiTro: [], quyen: [], coSoDuocPhep: [] };
}

function token(ten: string): TokenResponse {
  return {
    accessToken: `tok-${ten}`,
    hetHanLuc: '2026-11-23T00:00:00Z',
    nguoiDung: nguoiDung(ten),
  };
}

/** Chuyển vai trò phía client: giữ Quản trị gốc; làm mới phiên (cookie của Quản trị) luôn quay về Quản trị. */
describe('AuthService – đóng vai', () => {
  let ketThucGoi = 0;

  beforeEach(() => {
    ketThucGoi = 0;
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: XacThucService,
          useValue: {
            dangNhap: () => of(token('admin')),
            lamMoi: () => of(token('admin')),
          },
        },
        {
          provide: ChuyenVaiTroService,
          useValue: {
            chuyenVaiTroBatDau: () => of(token('giaovu.ct.hn')),
            chuyenVaiTroKetThuc: () => {
              ketThucGoi++;
              return of(undefined);
            },
          },
        },
      ],
    });
  });

  it('đóng vai: token và người dùng là tài khoản đích, nhớ Quản trị gốc', async () => {
    const auth = TestBed.inject(AuthService);
    await firstValueFrom(auth.dangNhap('admin', 'x'));
    await firstValueFrom(auth.batDauDongVai(5));
    expect(auth.token).toBe('tok-giaovu.ct.hn');
    expect(auth.nguoiDung()?.tenDangNhap).toBe('giaovu.ct.hn');
    expect(auth.dongVai()?.quanTri.tenDangNhap).toBe('admin');
  });

  it('quay về: gọi kết thúc (ghi nhật ký) rồi làm mới phiên → Quản trị', async () => {
    const auth = TestBed.inject(AuthService);
    await firstValueFrom(auth.dangNhap('admin', 'x'));
    await firstValueFrom(auth.batDauDongVai(5));
    await firstValueFrom(auth.quayVeQuanTri());
    expect(ketThucGoi).toBe(1);
    expect(auth.dongVai()).toBeNull();
    expect(auth.nguoiDung()?.tenDangNhap).toBe('admin');
    expect(auth.token).toBe('tok-admin');
  });

  it('token đóng vai hết hạn → làm mới phiên tự quay về Quản trị', async () => {
    const auth = TestBed.inject(AuthService);
    await firstValueFrom(auth.dangNhap('admin', 'x'));
    await firstValueFrom(auth.batDauDongVai(5));
    await firstValueFrom(auth.lamMoiToken());
    expect(auth.dongVai()).toBeNull();
    expect(auth.nguoiDung()?.tenDangNhap).toBe('admin');
  });
});
