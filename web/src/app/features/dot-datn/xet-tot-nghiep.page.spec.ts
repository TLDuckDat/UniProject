import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import type { DuKienTotNghiepItem } from '../../api/models/du-kien-tot-nghiep-item';
import type { LuotDayXetItem } from '../../api/models/luot-day-xet-item';
import { XetTotNghiepService } from '../../api/services/xet-tot-nghiep.service';
import { AuthService } from '../../core/auth/auth.service';
import {
  XetTotNghiepPage,
  chonMacDinh,
  coGoiYHaHang,
  maLoiNghiepVu,
  tenXepLoai,
  tomTatDayXet,
} from './xet-tot-nghiep.page';
import { XetTotNghiepExcelService } from './xet-tot-nghiep-excel.service';

function sv(maSV: string, extra: Partial<DuKienTotNghiepItem> = {}): DuKienTotNghiepItem {
  return {
    svTrongDotId: Number(maSV.replace(/\D/g, '')),
    maSV,
    hoTen: `SV ${maSV}`,
    gpa: 3.4,
    gpaDat: true,
    banCuoiDaNop: true,
    duDieuKienDayXet: true,
    daDayXet: false,
    ngayDayXetGanNhat: null,
    lyDo: [],
    xepLoai: 'Gioi',
    xepLoaiGoiY: 'Gioi',
    canCuGoiY: [],
    canhBao: [],
    ...extra,
  };
}

function loiNghiepVu(code: string): HttpErrorResponse {
  return new HttpErrorResponse({ status: 422, error: { code, detail: `Lỗi ${code}` } });
}

describe('xét tốt nghiệp – helper', () => {
  it('xếp loại hiển thị tiếng Việt có dấu', () => {
    expect(tenXepLoai('XuatSac')).toBe('Xuất sắc');
    expect(tenXepLoai('Gioi')).toBe('Giỏi');
    expect(tenXepLoai('Kha')).toBe('Khá');
    expect(tenXepLoai('TrungBinh')).toBe('Trung bình');
  });

  it('chỉ coi là gợi ý khi xếp loại gợi ý khác xếp loại theo GPA', () => {
    expect(coGoiYHaHang(sv('SV001', { xepLoai: 'XuatSac', xepLoaiGoiY: 'Gioi' }))).toBe(true);
    expect(coGoiYHaHang(sv('SV002', { xepLoai: 'Gioi', xepLoaiGoiY: 'Kha' }))).toBe(true);
    expect(coGoiYHaHang(sv('SV003', { xepLoai: 'Kha', xepLoaiGoiY: 'Kha' }))).toBe(false);
  });

  it('tóm tắt đếm đủ điều kiện, cảnh báo G03, gợi ý G05 và đã đẩy xét', () => {
    const tk = tomTatDayXet([
      sv('SV001'),
      sv('SV002', { duDieuKienDayXet: false, lyDo: ['Chưa nộp bản cuối'] }),
      sv('SV003', { canhBao: ['Thiếu chứng chỉ GDQP'] }),
      sv('SV004', {
        xepLoai: 'XuatSac',
        xepLoaiGoiY: 'Gioi',
        canCuGoiY: ['TC học lại'],
        daDayXet: true,
        ngayDayXetGanNhat: '2026-11-18T10:00:00',
      }),
    ]);
    expect(tk).toEqual({ tong: 4, duDieuKien: 3, coCanhBao: 1, goiYHaHang: 1, daDayXet: 1 });
  });

  it('mặc định chọn SV đủ điều kiện và chưa đẩy xét lần nào', () => {
    const ds = [
      sv('SV001'),
      sv('SV002', { duDieuKienDayXet: false }),
      sv('SV003', { daDayXet: true, ngayDayXetGanNhat: '2026-11-17T09:00:00' }),
    ];
    expect(chonMacDinh(ds)).toEqual([1]);
  });

  it('đọc đúng mã lỗi nghiệp vụ từ phản hồi lỗi của máy chủ', () => {
    expect(maLoiNghiepVu(loiNghiepVu('UPM_DAY_XET_DA_DAY'))).toBe('UPM_DAY_XET_DA_DAY');
    expect(maLoiNghiepVu(new Error('khác'))).toBeNull();
  });
});

describe('XetTotNghiepPage', () => {
  let fixture: ComponentFixture<XetTotNghiepPage>;
  const dsMau: DuKienTotNghiepItem[] = [
    sv('SV001'),
    sv('SV002', { duDieuKienDayXet: false, gpa: 1.8, gpaDat: false, lyDo: ['GPA dưới 2,00'] }),
    sv('SV003', { daDayXet: true, ngayDayXetGanNhat: '2026-11-17T09:00:00' }),
  ];
  const luotMau: LuotDayXetItem = {
    id: 9,
    thoiDiem: '2026-11-18T10:00:00',
    nguoiDay: 'pdt.hn',
    soSinhVien: 1,
  };

  let goiDayXet: unknown[];
  let goiLuotXlsx: unknown[];

  function taoTrang(xetApi: Partial<XetTotNghiepService>): void {
    TestBed.configureTestingModule({
      imports: [XetTotNghiepPage],
      providers: [
        provideRouter([]),
        { provide: XetTotNghiepService, useValue: xetApi },
        {
          provide: XetTotNghiepExcelService,
          useValue: {
            taiDanhSachDayXet: () => of(),
            taiLuot: (dotId: number, luotId: number) => {
              goiLuotXlsx.push([dotId, luotId]);
              return throwError(() => new Error('bỏ qua tải file trong test'));
            },
          },
        },
        { provide: AuthService, useValue: { coQuyen: () => true } },
      ],
    });
    fixture = TestBed.createComponent(XetTotNghiepPage);
    fixture.componentRef.setInput('id', 5);
  }

  function apiMacDinh(extra: Partial<XetTotNghiepService> = {}): Partial<XetTotNghiepService> {
    return {
      xetTotNghiepDanhSach: () => of(dsMau),
      xetTotNghiepDanhSachLuot: () => of([luotMau]),
      xetTotNghiepDayXet: (p: unknown) => {
        goiDayXet.push(p);
        return of(luotMau);
      },
      ...extra,
    };
  }

  beforeEach(() => {
    goiDayXet = [];
    goiLuotXlsx = [];
  });

  it('tải danh sách và lượt đẩy, hiện tóm tắt và đánh dấu SV đã đẩy', () => {
    taoTrang(apiMacDinh());
    fixture.detectChanges();

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Tổng: 3');
    expect(text).toContain('Đủ điều kiện: 2');
    expect(text).toContain('Đã đẩy xét: 1');
    expect(text).toContain('pdt.hn');
  });

  it('đẩy xét gửi đúng các SV đã chọn mặc định và chưa xác nhận đẩy lại', () => {
    taoTrang(apiMacDinh());
    fixture.detectChanges();

    fixture.componentInstance.dayXet();

    expect(goiDayXet).toEqual([{ dotId: 5, body: { svTrongDotIds: [1], xacNhanDayLai: false } }]);
    expect(fixture.componentInstance.canXacNhanDayLai()).toBe(false);
  });

  it('SV đã đẩy trước đó: máy chủ báo lỗi thì hiện xác nhận đẩy lại, không ghi lượt ngay', () => {
    taoTrang(
      apiMacDinh({
        xetTotNghiepDayXet: (p: unknown) => {
          goiDayXet.push(p);
          return throwError(() => loiNghiepVu('UPM_DAY_XET_DA_DAY'));
        },
      }),
    );
    fixture.detectChanges();
    const page = fixture.componentInstance;

    page.dayXet();

    expect(page.canXacNhanDayLai()).toBe(true);
    expect(page.loi()).toContain('Lỗi UPM_DAY_XET_DA_DAY');

    page.huyXacNhan();
    expect(page.canXacNhanDayLai()).toBe(false);
  });

  it('xác nhận đẩy lại gửi xacNhanDayLai = true với cùng danh sách đã chọn', () => {
    taoTrang(
      apiMacDinh({
        xetTotNghiepDayXet: (p: unknown) => {
          goiDayXet.push(p);
          return goiDayXet.length === 1
            ? throwError(() => loiNghiepVu('UPM_DAY_XET_DA_DAY'))
            : of(luotMau);
        },
      }),
    );
    fixture.detectChanges();
    const page = fixture.componentInstance;

    page.dayXet();
    page.dayXetXacNhan();

    expect(goiDayXet).toEqual([
      { dotId: 5, body: { svTrongDotIds: [1], xacNhanDayLai: false } },
      { dotId: 5, body: { svTrongDotIds: [1], xacNhanDayLai: true } },
    ]);
    expect(page.canXacNhanDayLai()).toBe(false);
  });

  it('lỗi khác không bật xác nhận đẩy lại', () => {
    taoTrang(
      apiMacDinh({
        xetTotNghiepDayXet: () => throwError(() => loiNghiepVu('UPM_DAY_XET_KHONG_DU_DK')),
      }),
    );
    fixture.detectChanges();

    fixture.componentInstance.dayXet();

    expect(fixture.componentInstance.canXacNhanDayLai()).toBe(false);
    expect(fixture.componentInstance.loi()).not.toBeNull();
  });

  it('tải Excel của một lượt gọi đúng đợt và lượt', () => {
    taoTrang(apiMacDinh());
    fixture.detectChanges();

    fixture.componentInstance.taiLuot(luotMau);

    expect(goiLuotXlsx).toEqual([[5, 9]]);
  });
});
