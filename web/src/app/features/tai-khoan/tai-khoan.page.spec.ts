import { HttpClient } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { of } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { TaiKhoanPage } from './tai-khoan.page';

describe('TaiKhoanPage', () => {
  function setup() {
    const nguoiDung = signal({
      id: 1,
      tenDangNhap: 'gv001',
      hoTen: 'Nguyễn Văn Giảng',
      email: 'gv001@example.edu.vn',
      vaiTro: [
        {
          maVaiTro: 'GiangVien',
          tenVaiTro: 'Giảng viên',
          maCoSo: 'HCM',
          tenKhoa: 'Khoa Công nghệ thông tin',
          tenBoMon: 'Bộ môn Kỹ thuật phần mềm',
        },
      ],
      quyen: ['DeTai.DeXuat'],
      coSoDuocPhep: [],
    });

    const http = {
      post: vi.fn(() => of(null)),
      put: vi.fn((_url: string, body: { email: string | null }) =>
        of({ ...nguoiDung(), email: body.email }),
      ),
    };

    const auth = {
      nguoiDung,
      quyen: () => new Set(nguoiDung().quyen),
      coQuyen: (...q: string[]) => q.some((x) => nguoiDung().quyen.includes(x)),
      coVaiTro: (...v: string[]) => v.some((x) => nguoiDung().vaiTro.some((r) => r.maVaiTro === x)),
      capNhatNguoiDung: vi.fn((nd) => nguoiDung.set(nd)),
    };

    TestBed.configureTestingModule({
      imports: [TaiKhoanPage],
      providers: [
        { provide: AuthService, useValue: auth },
        { provide: HttpClient, useValue: http },
      ],
    });

    const fixture = TestBed.createComponent(TaiKhoanPage);
    fixture.detectChanges();
    return { fixture, http, auth };
  }

  it('hiển thị thông tin cá nhân, form đổi mật khẩu và ẩn quyền chức năng', () => {
    const { fixture } = setup();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Tài khoản của tôi');
    expect(text).toContain('gv001');
    expect(text).toContain('Nguyễn Văn Giảng');
    expect(text).toContain('Đổi mật khẩu');
    expect(text).toContain('Cập nhật mật khẩu');
    expect(text).not.toContain('Quyền chức năng');
  });

  it('báo lỗi khi mật khẩu xác nhận không khớp với mật khẩu mới', () => {
    const { fixture, http } = setup();
    const comp = fixture.componentInstance as unknown as {
      formMatKhau: {
        setValue(v: {
          matKhauHienTai: string;
          matKhauMoi: string;
          xacNhanMatKhauMoi: string;
        }): void;
      };
      doiMatKhau(): void;
    };

    comp.formMatKhau.setValue({
      matKhauHienTai: 'Upm@123456',
      matKhauMoi: 'Moi@123456',
      xacNhanMatKhauMoi: 'Khac@123456',
    });
    comp.doiMatKhau();
    fixture.detectChanges();

    expect(http.post).not.toHaveBeenCalled();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Mật khẩu xác nhận không khớp với mật khẩu mới.',
    );
  });

  it('gửi yêu cầu đổi mật khẩu khi thông tin hợp lệ', () => {
    const { fixture, http } = setup();
    const comp = fixture.componentInstance as unknown as {
      formMatKhau: {
        setValue(v: {
          matKhauHienTai: string;
          matKhauMoi: string;
          xacNhanMatKhauMoi: string;
        }): void;
      };
      doiMatKhau(): void;
    };

    comp.formMatKhau.setValue({
      matKhauHienTai: 'Upm@123456',
      matKhauMoi: 'Moi@123456',
      xacNhanMatKhauMoi: 'Moi@123456',
    });
    comp.doiMatKhau();
    fixture.detectChanges();

    expect(http.post).toHaveBeenCalledWith('/api/v1/auth/doi-mat-khau', {
      matKhauHienTai: 'Upm@123456',
      matKhauMoi: 'Moi@123456',
    });
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Đã đổi mật khẩu thành công.',
    );
  });

  it('cho phép bật/tắt hiển thị hướng dẫn sử dụng theo tài khoản', () => {
    localStorage.clear();
    const { fixture } = setup();
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain('Tùy chọn giao diện & Hướng dẫn sử dụng');
    expect(el.querySelector('app-huong-dan-note .hd-wrap')).not.toBeNull();

    const comp = fixture.componentInstance as unknown as {
      huongDan: { hienHuongDan(): boolean; datHienHuongDan(bat: boolean): void };
    };
    comp.huongDan.datHienHuongDan(false);
    fixture.detectChanges();

    expect(comp.huongDan.hienHuongDan()).toBe(false);
    expect(localStorage.getItem('upm.huongDan.gv001')).toBe('0');
    expect(el.querySelector('app-huong-dan-note .hd-wrap')).toBeNull();
  });
});
