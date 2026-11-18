import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { ThanhVienHoiDongItem } from '../../api/models/thanh-vien-hoi-dong-item';
import { DanhMucService } from '../../api/services/danh-muc.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { TepDinhKemService } from '../../api/services/tep-dinh-kem.service';
import { AuthService } from '../../core/auth/auth.service';
import { HoiDongPage, thongBaoLoi, trucTuyenChuaDu } from './hoi-dong.page';

function tv(id: number, extra: Partial<ThanhVienHoiDongItem> = {}): ThanhVienHoiDongItem {
  return {
    id,
    giangVienId: id,
    hoTen: `GV ${id}`,
    chucDanh: 'UyVien',
    coMat: false,
    dangHieuLuc: true,
    dongYTrucTuyen: null,
    ...extra,
  };
}

function hd(extra: Partial<HoiDongItem> = {}): HoiDongItem {
  return {
    id: 7,
    dotId: 1,
    khoaId: 1,
    maHD: 'HD-01',
    tenHD: 'Hội đồng 1',
    hinhThuc: 'TrucTiep',
    trangThai: 'Nhap',
    canhBao: [],
    kiemTra: [],
    thanhViens: [tv(1, { chucDanh: 'ChuTich' }), tv(2, { chucDanh: 'ThuKy' }), tv(3)],
    ...extra,
  };
}

describe('hội đồng – helper', () => {
  it('trực tuyến: báo đủ các điều kiện E08 còn thiếu', () => {
    const thieu = trucTuyenChuaDu(hd({ hinhThuc: 'TrucTuyen', linkGhiHinh: null }));
    expect(thieu).toContain('Chưa đủ thành viên đồng ý trực tuyến');
    expect(thieu).toContain('Chưa có link ghi hình');
    expect(thieu).not.toContain('Cần ít nhất 3 thành viên');
  });

  it('trực tuyến đủ điều kiện thì không báo gì', () => {
    const ds = hd({
      hinhThuc: 'TrucTuyen',
      linkGhiHinh: 'https://meet.example/x',
      thanhViens: [1, 2, 3].map((i) => tv(i, { dongYTrucTuyen: true })),
    });
    expect(trucTuyenChuaDu(ds)).toEqual([]);
  });

  it('trực tiếp không áp E08', () => {
    expect(trucTuyenChuaDu(hd({ hinhThuc: 'TrucTiep' }))).toEqual([]);
  });

  it('lấy thông báo lỗi nghiệp vụ từ ProblemDetails', () => {
    const e = new HttpErrorResponse({
      status: 422,
      error: { code: 'UPM_E01_THANH_PHAN_HOI_DONG', detail: 'Thiếu Thư ký.' },
    });
    expect(thongBaoLoi(e)).toBe('Thiếu Thư ký.');
  });
});

describe('HoiDongPage', () => {
  let fixture: ComponentFixture<HoiDongPage>;
  let tao: { body?: unknown; loi?: unknown };
  const quyen = signal(['HoiDong.DeXuat']);
  const dsHd = [hd()];

  beforeEach(() => {
    tao = {};
    const hoiDongApi = {
      hoiDongDanhSach: () => of(dsHd),
      hoiDongTao: (p: { body?: unknown }) => {
        tao.body = p.body;
        return tao.loi ? throwError(() => tao.loi) : of(hd({ id: 9, maHD: 'HD-NEW' }));
      },
      hoiDongGhiNhanQuyetDinh: () => of(hd()),
      hoiDongThayThanhVien: () => of(hd()),
      hoiDongCauHinhTrucTuyen: () => of(hd()),
    };
    const danhMucApi = {
      apiV1DanhMucLoaiGet: (p: { loai: string }) =>
        of({
          items:
            p.loai === 'khoa'
              ? [{ id: 1, ma: 'CT', ten: 'Cơ khí – Cầu đường' }]
              : [{ id: 11, ma: 'GV001', ten: 'Nguyễn A' }],
          page: 1,
          pageSize: 200,
          total: 1,
        }),
    };
    TestBed.configureTestingModule({
      imports: [HoiDongPage],
      providers: [
        provideRouter([]),
        { provide: HoiDongService, useValue: hoiDongApi },
        { provide: DanhMucService, useValue: danhMucApi },
        {
          provide: TepDinhKemService,
          useValue: {
            tepTaiLen: () => of({ tepId: 5, tenGoc: 'qd.pdf' }),
            tepGioiHan: () => of({ quyenMB: 100, taiLieuKhacMB: 20, tongMB: 110 }),
          },
        },
        {
          provide: AuthService,
          useValue: { coQuyen: (...q: string[]) => q.some((x) => quyen().includes(x)) },
        },
      ],
    });
    fixture = TestBed.createComponent(HoiDongPage);
    fixture.componentRef.setInput('id', 1);
  });

  it('tải danh sách HĐ của đợt và chọn để xem chi tiết', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    expect(page.dsHd().map((h) => h.maHD)).toEqual(['HD-01']);
    page.chonHd(dsHd[0]);
    expect(page.hdChon()?.maHD).toBe('HD-01');
    expect(page.thanhVienHieuLuc().length).toBe(3);
  });

  it('đề xuất HĐ mở sẵn 3 dòng thành viên và gửi đúng body', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    page.moTaoHd();
    expect(page.thanhViens.length).toBe(3);
    page.formTao.patchValue({ maHD: 'HD-NEW', tenHD: 'Hội đồng mới', khoaId: 1 });
    page.thanhViens.at(0).patchValue({ giangVienId: 11, chucDanh: 'ChuTich' });
    page.taoHd();
    expect(tao.body).toEqual({
      maHD: 'HD-NEW',
      tenHD: 'Hội đồng mới',
      khoaId: 1,
      hinhThuc: 'TrucTiep',
      linkGhiHinh: null,
      thanhViens: [{ giangVienId: 11, chucDanh: 'ChuTich' }],
    });
  });

  it('lỗi E01 từ server hiện ngay trên form đề xuất', () => {
    tao.loi = new HttpErrorResponse({
      status: 422,
      error: { code: 'UPM_E01_THANH_PHAN_HOI_DONG', detail: 'Hội đồng phải có đúng 1 Chủ tịch.' },
    });
    fixture.detectChanges();
    const page = fixture.componentInstance;
    page.moTaoHd();
    page.formTao.patchValue({ maHD: 'HD-X', tenHD: 'HĐ lỗi', khoaId: 1 });
    page.taoHd();
    expect(page.formLoi()).toBe('Hội đồng phải có đúng 1 Chủ tịch.');
  });
});
