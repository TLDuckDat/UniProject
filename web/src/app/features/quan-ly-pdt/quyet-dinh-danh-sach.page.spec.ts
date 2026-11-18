import { HttpErrorResponse } from '@angular/common/http';
import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { of, throwError } from 'rxjs';

import type { QuyetDinhItem } from '../../api/models/quyet-dinh-item';
import { QuyetDinhService } from '../../api/services/quyet-dinh.service';
import { AuthService } from '../../core/auth/auth.service';
import { QuyetDinhDanhSachPage } from './quyet-dinh-danh-sach.page';

const trong = { items: [], total: 0, page: 1, pageSize: 20 };

describe('QuyetDinhDanhSachPage', () => {
  beforeAll(() => registerLocaleData(localeVi));

  let fixture: ComponentFixture<QuyetDinhDanhSachPage>;
  let api: {
    quyetDinhDanhSach: ReturnType<typeof vi.fn>;
    quyetDinhTao: ReturnType<typeof vi.fn>;
  };
  let router: Router;

  function taoTrang(taoTraVe = of({ id: 77 } as QuyetDinhItem)): void {
    api = {
      quyetDinhDanhSach: vi.fn(() => of(trong)),
      quyetDinhTao: vi.fn(() => taoTraVe),
    };
    TestBed.configureTestingModule({
      imports: [QuyetDinhDanhSachPage],
      providers: [
        provideRouter([]),
        provideNzIconsTesting(),
        provideNzI18n(vi_VN),
        { provide: QuyetDinhService, useValue: api },
        // Cơ sở đang làm việc của người dùng (HN) – nguồn cơ sở khi tạo nháp.
        {
          provide: AuthService,
          useValue: { coSoDangLamViec: () => ({ id: 1, maCoSo: 'HN', tenCoSo: 'HN' }) },
        },
      ],
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(QuyetDinhDanhSachPage);
    fixture.detectChanges();
  }

  function dienForm(): void {
    const page = fixture.componentInstance;
    page.formTao.setValue({
      soQuyetDinh: 'QD-2026-001',
      ngayKy: new Date(2026, 10, 18),
      loaiQD: 'GiaoDATN',
      nguoiKy: '  Hiệu trưởng ',
      ghiChu: '',
    });
  }

  it('tải danh sách không lọc, rồi gửi đúng trạng thái khi chọn lọc Nháp', () => {
    taoTrang();
    expect(api.quyetDinhDanhSach).toHaveBeenLastCalledWith({
      loai: undefined,
      trangThai: undefined,
      page: 1,
      pageSize: 20,
    });

    fixture.componentInstance.doiTrangThai('Nhap');

    expect(api.quyetDinhDanhSach).toHaveBeenLastCalledWith({
      loai: undefined,
      trangThai: 'Nhap',
      page: 1,
      pageSize: 20,
    });
  });

  it('tạo nháp gửi đúng nội dung (cơ sở đang làm việc, ngày yyyy-mm-dd, tên đã cắt khoảng trắng) và mở chi tiết', () => {
    taoTrang();
    const page = fixture.componentInstance;
    page.moTaoNhap();
    dienForm();

    page.tao();

    expect(api.quyetDinhTao).toHaveBeenCalledWith({
      body: {
        coSoId: 1,
        soQuyetDinh: 'QD-2026-001',
        ngayKy: '2026-11-18',
        loaiQD: 'GiaoDATN',
        nguoiKy: 'Hiệu trưởng',
        fileScanId: null,
        ghiChu: null,
      },
    });
    expect(router.navigate).toHaveBeenCalledWith(['/quan-ly-pdt/quyet-dinh', 77]);
  });

  it('form thiếu thông tin bắt buộc thì không gọi API', () => {
    taoTrang();
    const page = fixture.componentInstance;
    page.moTaoNhap();

    page.tao();

    expect(api.quyetDinhTao).not.toHaveBeenCalled();
    expect(page.formTao.invalid).toBe(true);
  });

  it('lỗi nghiệp vụ từ máy chủ (ví dụ số trùng) hiển thị nguyên văn', () => {
    taoTrang(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 422,
            error: { detail: 'Số quyết định đã tồn tại trong cơ sở.' },
          }),
      ),
    );
    const page = fixture.componentInstance;
    page.moTaoNhap();
    dienForm();

    page.tao();

    expect(page.loi()).toBe('Số quyết định đã tồn tại trong cơ sở.');
    expect(page.dangTao()).toBe(false);
    expect(router.navigate).not.toHaveBeenCalled();
  });
});
