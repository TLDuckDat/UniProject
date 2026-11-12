import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';

import { provideApiConfiguration } from '../../api/api-configuration';
import { AuthService } from '../../core/auth/auth.service';
import { PhongBaoVePage } from './phong-bao-ve.page';

describe('PhongBaoVePage', () => {
  let fixture: ComponentFixture<PhongBaoVePage>;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    const auth = {
      coSoDuocPhep: signal([{ id: 1, maCoSo: 'HN', tenCoSo: 'Hà Nội' }]),
      coSoDangLamViec: signal({ id: 1, maCoSo: 'HN', tenCoSo: 'Hà Nội' }),
    };
    TestBed.configureTestingModule({
      imports: [PhongBaoVePage],
      providers: [
        provideApiConfiguration('http://test'),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideNoopAnimations(),
        { provide: AuthService, useValue: auth as unknown as AuthService },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PhongBaoVePage);
  });

  afterEach(() => httpTesting.verify());

  it('tải danh mục theo cơ sở đang làm việc khi mở trang', () => {
    fixture.detectChanges();
    const req = httpTesting.expectOne((r) => r.url === 'http://test/api/v1/phong-bao-ve' && r.params.get('coSoId') === '1');
    expect(req.request.method).toBe('GET');
    req.flush([{ id: 5, coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: true }]);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('P.101');
  });

  it('ngừng sử dụng gửi PUT với conSuDung = false, không xóa phòng', () => {
    fixture.detectChanges();
    httpTesting.expectOne((r) => r.params.get('coSoId') === '1').flush([
      { id: 5, coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: true },
    ]);
    fixture.detectChanges();

    fixture.componentInstance.ngungSuDung({ id: 5, coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: true });
    const put = httpTesting.expectOne('http://test/api/v1/phong-bao-ve/5');
    expect(put.request.method).toBe('PUT');
    expect(put.request.body).toEqual({ coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: false });
    put.flush({ id: 5, coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: false });
    httpTesting.expectOne((r) => r.params.get('coSoId') === '1').flush([]);
  });

  it('form không hợp lệ khi tên phòng trống hoặc sức chứa < 1', () => {
    fixture.detectChanges();
    httpTesting.expectOne((r) => r.params.get('coSoId') === '1').flush([]);
    const page = fixture.componentInstance;
    page.moForm(null);
    expect(page.form.invalid).toBe(true);
    page.form.patchValue({ tenPhong: 'P.202', sucChua: 0 });
    expect(page.form.invalid).toBe(true);
    page.form.patchValue({ sucChua: 30 });
    expect(page.form.valid).toBe(true);
  });
});
