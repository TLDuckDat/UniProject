import { registerLocaleData } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import localeVi from '@angular/common/locales/vi';
import { TestBed, type ComponentFixture } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { of, throwError } from 'rxjs';

import type { QuyetDinhChiTietItem } from '../../api/models/quyet-dinh-chi-tiet-item';
import type { QuyetDinhItem } from '../../api/models/quyet-dinh-item';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { QuyetDinhService } from '../../api/services/quyet-dinh.service';
import { TepDinhKemService } from '../../api/services/tep-dinh-kem.service';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { QuyetDinhChiTietPage } from './quyet-dinh-chi-tiet.page';
import { QuyetDinhTepService } from './quyet-dinh-tep.service';

function qd(extra: Partial<QuyetDinhItem> = {}): QuyetDinhItem {
  return {
    id: 5,
    coSoId: 1,
    soQuyetDinh: 'QD-2026-010',
    ngayKy: '2026-11-18',
    loaiQD: 'GiaoDATN',
    nguoiKy: null,
    fileScanId: null,
    daKhoaDuLieu: false,
    ghiChu: null,
    soDoiTuong: 0,
    trangThai: 'Nhap',
    quyetDinhGocId: null,
    ...extra,
  };
}

function chiTiet(
  quyetDinh: QuyetDinhItem,
  extra: Partial<QuyetDinhChiTietItem> = {},
): QuyetDinhChiTietItem {
  return { quyetDinh, doiTuong: [], dieuChinh: [], ...extra };
}

describe('QuyetDinhChiTietPage', () => {
  beforeAll(() => registerLocaleData(localeVi));

  let fixture: ComponentFixture<QuyetDinhChiTietPage>;
  let api: Record<string, ReturnType<typeof vi.fn>>;
  let tepApi: { tepTaiLen: ReturnType<typeof vi.fn> };
  let gioiHan: { kiemFile: ReturnType<typeof vi.fn> };
  let router: Router;

  function taoTrang(
    ct: QuyetDinhChiTietItem,
    ghiDe: Record<string, ReturnType<typeof vi.fn>> = {},
  ): void {
    api = {
      quyetDinhChiTiet: vi.fn(() => of(ct)),
      quyetDinhBanHanh: vi.fn(() => of(qd({ trangThai: 'BanHanh', daKhoaDuLieu: true }))),
      quyetDinhBoDoiTuong: vi.fn(() => of(ct)),
      quyetDinhGanDoiTuong: vi.fn(() => of(ct)),
      quyetDinhCapNhat: vi.fn(() => of(ct.quyetDinh)),
      quyetDinhGanFileScan: vi.fn(() => of(ct.quyetDinh)),
      quyetDinhDieuChinh: vi.fn(() =>
        of(qd({ id: 12, soQuyetDinh: 'QD-DC-01', trangThai: 'Nhap', quyetDinhGocId: 5 })),
      ),
      ...ghiDe,
    };
    tepApi = { tepTaiLen: vi.fn(() => of({ tepId: 9, tenGoc: 'qd.pdf' })) };
    gioiHan = { kiemFile: vi.fn(() => of(null)) };
    TestBed.configureTestingModule({
      imports: [QuyetDinhChiTietPage],
      providers: [
        provideRouter([]),
        provideNzIconsTesting(),
        provideNzI18n(vi_VN),
        { provide: QuyetDinhService, useValue: api },
        {
          provide: DotDatnService,
          useValue: {
            dotDatnDanhSach: vi.fn(() => of({ items: [], total: 0, page: 1, pageSize: 100 })),
            dotDatnHoSo: vi.fn(() =>
              of({ items: [], total: 0, page: 1, pageSize: 20, thongKe: [] }),
            ),
          },
        },
        { provide: HoiDongService, useValue: { hoiDongDanhSach: vi.fn(() => of([])) } },
        { provide: TepDinhKemService, useValue: tepApi },
        { provide: GioiHanTepService, useValue: gioiHan },
        {
          provide: QuyetDinhTepService,
          useValue: { taiBanScan: vi.fn(() => of({ blob: new Blob(), tenFile: 'qd.pdf' })) },
        },
      ],
    });
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    fixture = TestBed.createComponent(QuyetDinhChiTietPage);
    fixture.componentRef.setInput('id', 5);
    fixture.detectChanges();
  }

  it('nháp thiếu bản scan: ban hành bị khóa và nêu lý do', () => {
    taoTrang(chiTiet(qd()));
    const page = fixture.componentInstance;

    expect(page.coTheBanHanh()).toBe(false);
    expect(page.lyDoKhongBanHanh()).toContain('Thiếu bản scan');
  });

  it('nháp thiếu số quyết định: không cho ban hành và không gọi API', () => {
    taoTrang(chiTiet(qd({ soQuyetDinh: '', fileScanId: 9 })));
    const page = fixture.componentInstance;

    expect(page.coTheBanHanh()).toBe(false);
    page.banHanh();
    expect(api['quyetDinhBanHanh']).not.toHaveBeenCalled();
  });

  it('nháp đủ số và scan: ban hành gọi API rồi tải lại chi tiết ở trạng thái đã ban hành', () => {
    taoTrang(chiTiet(qd({ fileScanId: 9 })));
    const page = fixture.componentInstance;
    expect(page.coTheBanHanh()).toBe(true);

    page.banHanh();

    expect(api['quyetDinhBanHanh']).toHaveBeenCalledWith({ id: 5 });
    expect(api['quyetDinhChiTiet']).toHaveBeenCalledTimes(2);
  });

  it('lưu nháp gửi đúng số, ngày yyyy-mm-dd, loại và để trống người ký/ghi chú', () => {
    taoTrang(chiTiet(qd()));
    const page = fixture.componentInstance;
    page.formSua.patchValue({ soQuyetDinh: '  QD-2026-011 ' });

    page.luuNhap();

    expect(api['quyetDinhCapNhat']).toHaveBeenCalledWith({
      id: 5,
      body: {
        soQuyetDinh: 'QD-2026-011',
        ngayKy: '2026-11-18',
        loaiQD: 'GiaoDATN',
        nguoiKy: null,
        ghiChu: null,
      },
    });
  });

  it('bỏ đối tượng gọi API với mã đối tượng', () => {
    taoTrang(
      chiTiet(qd({ soDoiTuong: 1 }), {
        doiTuong: [
          {
            id: 31,
            maSV: '6551019001',
            svTrongDotId: 7,
            hoiDongId: null,
            phanCongId: null,
            diemDATNId: null,
          },
        ],
      }),
    );

    fixture.componentInstance.boDoiTuong(31);

    expect(api['quyetDinhBoDoiTuong']).toHaveBeenCalledWith({ id: 5, doiTuongId: 31 });
  });

  it('quyết định đã ban hành: tạo điều chỉnh gửi đúng nội dung và chuyển sang quyết định mới', () => {
    taoTrang(chiTiet(qd({ trangThai: 'BanHanh', daKhoaDuLieu: true, fileScanId: 9 })));
    const page = fixture.componentInstance;
    page.dangMoDieuChinh.set(true);
    page.formDieuChinh.setValue({
      soQuyetDinh: 'QD-DC-01',
      ngayKy: new Date(2026, 10, 20),
      nguoiKy: '',
      ghiChu: 'Đổi GVHD',
    });

    page.taoDieuChinh();

    expect(api['quyetDinhDieuChinh']).toHaveBeenCalledWith({
      id: 5,
      body: { soQuyetDinh: 'QD-DC-01', ngayKy: '2026-11-20', nguoiKy: null, ghiChu: 'Đổi GVHD' },
    });
    expect(router.navigate).toHaveBeenCalledWith(['/quan-ly-pdt/quyet-dinh', 12]);
  });

  it('quyết định đã ban hành không hiện ô sửa và không cho bỏ đối tượng', () => {
    taoTrang(
      chiTiet(qd({ trangThai: 'BanHanh', daKhoaDuLieu: true, fileScanId: 9 }), {
        doiTuong: [
          {
            id: 31,
            maSV: '6551019001',
            svTrongDotId: 7,
            hoiDongId: null,
            phanCongId: null,
            diemDATNId: null,
          },
        ],
      }),
    );
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Đã ban hành');
    expect(text).not.toContain('Lưu nháp');
    expect(text).toContain('Tạo quyết định điều chỉnh');
  });

  it('chọn bản scan vượt giới hạn: báo kèm giới hạn và không tải lên', () => {
    taoTrang(chiTiet(qd()));
    const page = fixture.componentInstance;
    gioiHan.kiemFile.mockReturnValue(of('Tệp «lon.pdf» dung lượng 25 MB, vượt giới hạn 20 MB.'));
    const tep = new File(['x'], 'lon.pdf');

    page.chonScan({ target: { files: [tep], value: 'C:\\fake' } } as unknown as Event);

    expect(tepApi.tepTaiLen).not.toHaveBeenCalled();
    expect(page.loi()).toContain('vượt giới hạn 20 MB');
  });

  it('chọn bản scan hợp lệ: tải lên rồi gắn vào nháp', () => {
    taoTrang(chiTiet(qd()));
    const page = fixture.componentInstance;
    const tep = new File(['%PDF'], 'qd.pdf');

    page.chonScan({ target: { files: [tep], value: '' } } as unknown as Event);

    expect(tepApi.tepTaiLen).toHaveBeenCalledWith({ body: { File: tep } });
    expect(api['quyetDinhGanFileScan']).toHaveBeenCalledWith({ id: 5, body: { fileId: 9 } });
  });

  it('lỗi máy chủ khi ban hành hiển thị nguyên văn và không đổi trạng thái', () => {
    taoTrang(chiTiet(qd({ fileScanId: 9 })), {
      quyetDinhBanHanh: vi.fn(() =>
        throwError(
          () => new HttpErrorResponse({ status: 422, error: { detail: 'Quyết định chưa có số.' } }),
        ),
      ),
    });
    const page = fixture.componentInstance;

    page.banHanh();

    expect(page.loi()).toBe('Quyết định chưa có số.');
  });
});
