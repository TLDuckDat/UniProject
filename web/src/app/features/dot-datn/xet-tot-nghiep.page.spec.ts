import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import type { DuKienTotNghiepItem } from '../../api/models/du-kien-tot-nghiep-item';
import { XetTotNghiepService } from '../../api/services/xet-tot-nghiep.service';
import { AuthService } from '../../core/auth/auth.service';
import { XetTotNghiepPage, coGoiYHaHang, tenXepLoai, tomTatDayXet } from './xet-tot-nghiep.page';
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
    lyDo: [],
    xepLoai: 'Gioi',
    xepLoaiGoiY: 'Gioi',
    canCuGoiY: [],
    canhBao: [],
    ...extra,
  };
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

  it('tóm tắt đếm đủ điều kiện, cảnh báo G03 và gợi ý G05', () => {
    const tk = tomTatDayXet([
      sv('SV001'),
      sv('SV002', { duDieuKienDayXet: false, lyDo: ['Chưa nộp bản cuối'] }),
      sv('SV003', { canhBao: ['Thiếu chứng chỉ GDQP'] }),
      sv('SV004', { xepLoai: 'XuatSac', xepLoaiGoiY: 'Gioi', canCuGoiY: ['TC học lại'] }),
    ]);
    expect(tk).toEqual({ tong: 4, duDieuKien: 3, coCanhBao: 1, goiYHaHang: 1 });
  });
});

describe('XetTotNghiepPage', () => {
  let fixture: ComponentFixture<XetTotNghiepPage>;
  const dsMau: DuKienTotNghiepItem[] = [
    sv('SV001'),
    sv('SV002', {
      duDieuKienDayXet: false,
      gpa: 1.8,
      gpaDat: false,
      lyDo: ['GPA dưới 2,00'],
    }),
  ];
  let goiDanhSach: unknown[] = [];

  function taoTrang(xetApi: Partial<XetTotNghiepService>, excelApi: object): void {
    TestBed.configureTestingModule({
      imports: [XetTotNghiepPage],
      providers: [
        provideRouter([]),
        { provide: XetTotNghiepService, useValue: xetApi },
        { provide: XetTotNghiepExcelService, useValue: excelApi },
        { provide: AuthService, useValue: { coQuyen: () => true } },
      ],
    });
    fixture = TestBed.createComponent(XetTotNghiepPage);
    fixture.componentRef.setInput('id', 5);
  }

  beforeEach(() => {
    goiDanhSach = [];
  });

  it('tải danh sách theo đợt và hiển thị tóm tắt', () => {
    taoTrang(
      {
        xetTotNghiepDanhSach: (p) => {
          goiDanhSach.push(p);
          return of(dsMau);
        },
      },
      { taiDanhSachDayXet: () => of() },
    );
    fixture.detectChanges();

    expect(goiDanhSach).toEqual([{ dotId: 5 }]);
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Tổng: 2');
    expect(text).toContain('Đủ điều kiện: 1');
    expect(text).toContain('SV001');
    expect(text).toContain('SV002');
  });

  it('hiện thông báo lỗi khi tải danh sách thất bại', () => {
    taoTrang(
      { xetTotNghiepDanhSach: () => throwError(() => new Error('Mạng lỗi')) },
      { taiDanhSachDayXet: () => of() },
    );
    fixture.detectChanges();

    expect(fixture.componentInstance.loi()).not.toBeNull();
    expect(fixture.componentInstance.dangTai()).toBe(false);
  });

  it('đẩy xét khi xuất file lỗi thì giữ thông báo và tắt trạng thái đang xuất', () => {
    const goiXuat: number[] = [];
    taoTrang(
      { xetTotNghiepDanhSach: () => of(dsMau) },
      {
        taiDanhSachDayXet: (dotId: number) => {
          goiXuat.push(dotId);
          return throwError(() => new Error('Máy chủ lỗi'));
        },
      },
    );
    fixture.detectChanges();

    fixture.componentInstance.dayXet();

    expect(goiXuat).toEqual([5]);
    expect(fixture.componentInstance.loi()).not.toBeNull();
    expect(fixture.componentInstance.dangXuat()).toBe(false);
  });
});
