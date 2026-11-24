import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';

import { provideApiConfiguration } from '../../api/api-configuration';
import { AuthService } from '../../core/auth/auth.service';
import { PhongBaoVePage } from './phong-bao-ve.page';

describe('PhongBaoVePage', () => {
  let fixture: ComponentFixture<PhongBaoVePage>;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    const auth = {
      coSoDuocPhep: signal([{ id: 1, maCoSo: 'HCM', tenCoSo: 'TP.HCM' }]),
      coSoDangLamViec: signal({ id: 1, maCoSo: 'HCM', tenCoSo: 'TP.HCM' }),
    };
    TestBed.configureTestingModule({
      imports: [PhongBaoVePage],
      providers: [
        provideApiConfiguration('http://test'),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: auth as unknown as AuthService },
      ],
    });
    httpTesting = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(PhongBaoVePage);
  });

  afterEach(() => httpTesting.verify());

  it('tải danh mục theo cơ sở đang làm việc khi mở trang', () => {
    fixture.detectChanges();
    const req = httpTesting.expectOne(
      (r) => r.url === 'http://test/api/v1/phong-bao-ve' && r.params.get('coSoId') === '1',
    );
    expect(req.request.method).toBe('GET');
    req.flush([{ id: 5, coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: true }]);
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('P.101');
  });

  it('ngừng sử dụng gửi PUT với conSuDung = false, không xóa phòng', () => {
    fixture.detectChanges();
    httpTesting
      .expectOne((r) => r.params.get('coSoId') === '1')
      .flush([{ id: 5, coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: true }]);
    fixture.detectChanges();

    fixture.componentInstance.ngungSuDung({
      id: 5,
      coSoId: 1,
      tenPhong: 'P.101',
      sucChua: 40,
      conSuDung: true,
    });
    const put = httpTesting.expectOne('http://test/api/v1/phong-bao-ve/5');
    expect(put.request.method).toBe('PUT');
    expect(put.request.body).toEqual({
      coSoId: 1,
      tenPhong: 'P.101',
      sucChua: 40,
      conSuDung: false,
    });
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

  it('bảng lọc theo tên phòng và phân trang phía client', () => {
    fixture.detectChanges();
    httpTesting
      .expectOne((r) => r.params.get('coSoId') === '1')
      .flush([
        { id: 1, coSoId: 1, tenPhong: 'P.101', sucChua: 40, conSuDung: true },
        { id: 2, coSoId: 1, tenPhong: 'P.102', sucChua: 30, conSuDung: false },
        { id: 3, coSoId: 1, tenPhong: 'Hội trường', sucChua: 120, conSuDung: true },
      ]);
    const page = fixture.componentInstance;
    expect(page.tong()).toBe(3);
    expect(page.rowsHienThi().map((r) => r['tenPhong'])).toEqual(['P.101', 'P.102', 'Hội trường']);

    page.capNhatTruyVan({ page: 1, pageSize: 20, desc: false, q: 'p.10' });
    expect(page.rowsHienThi().map((r) => r['tenPhong'])).toEqual(['P.101', 'P.102']);

    page.capNhatTruyVan({ page: 1, pageSize: 20, sort: 'sucChua', desc: true, q: '' });
    expect(page.rowsHienThi().map((r) => r['tenPhong'])).toEqual(['Hội trường', 'P.101', 'P.102']);

    page.capNhatTruyVan({ page: 2, pageSize: 2, desc: false, q: '' });
    expect(page.rowsHienThi().map((r) => r['tenPhong'])).toEqual(['Hội trường']);
    expect(page.rowsHienThi()[0]['trangThai']).toBe('Đang sử dụng');
  });
});
