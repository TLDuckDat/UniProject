import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { of } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { LoginPage } from './login.page';

describe('LoginPage', () => {
  const dangNhap = vi.fn();
  let fixture: ComponentFixture<LoginPage>;
  let navigate: ReturnType<typeof vi.spyOn>;

  beforeEach(async () => {
    dangNhap.mockReset().mockReturnValue(of(undefined));
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [
        provideRouter([]),
        provideNzIconsTesting(),
        { provide: AuthService, useValue: { dangNhap } },
      ],
    });
    navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture = TestBed.createComponent(LoginPage);
    await fixture.whenStable();
  });

  function nhap(ten: string, matKhau: string): void {
    const el = fixture.nativeElement as HTMLElement;
    const input = (id: string, v: string) => {
      const i = el.querySelector<HTMLInputElement>(`#${id}`)!;
      i.value = v;
      i.dispatchEvent(new Event('input'));
    };
    input('tenDangNhap', ten);
    input('matKhau', matKhau);
  }

  const submit = async () => {
    (fixture.nativeElement as HTMLElement)
      .querySelector('form')!
      .dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  };

  it('form trống: không gọi đăng nhập', async () => {
    await submit();

    expect(dangNhap).not.toHaveBeenCalled();
  });

  it('hợp lệ: đăng nhập rồi chuyển tới returnUrl nội bộ', async () => {
    fixture.componentRef.setInput('returnUrl', '/de-tai');
    nhap('  pdt ', 'Upm@123456');

    await submit();

    expect(dangNhap).toHaveBeenCalledWith('pdt', 'Upm@123456');
    expect(navigate).toHaveBeenCalledWith('/de-tai');
  });

  it('chặn open redirect: returnUrl ra ngoài site → về trang chủ', async () => {
    fixture.componentRef.setInput('returnUrl', '//evil.example.com');
    nhap('pdt', 'x');

    await submit();

    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('bỏ qua returnUrl là /403 hoặc /dang-nhap → chuyển về trang chủ', async () => {
    fixture.componentRef.setInput('returnUrl', '/403');
    nhap('admin', '123@UTC2');
    await submit();
    expect(navigate).toHaveBeenCalledWith('/');

    navigate.mockClear();
    fixture.componentRef.setInput('returnUrl', '/dang-nhap');
    nhap('admin', '123@UTC2');
    await submit();
    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('nếu returnUrl sau khi đăng nhập lại rơi vào /403 thì tự quay về trang chủ', async () => {
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'url', 'get').mockReturnValue('/403');
    fixture.componentRef.setInput('returnUrl', '/dot-datn');
    nhap('admin', '123@UTC2');

    await submit();

    expect(navigate).toHaveBeenNthCalledWith(1, '/dot-datn');
    expect(navigate).toHaveBeenNthCalledWith(2, '/');
  });
});
