import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import type { XetBaoVeHoSoItem } from '../../api/models/xet-bao-ve-ho-so-item';
import type { XetBaoVeJobItem } from '../../api/models/xet-bao-ve-job-item';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { XetBaoVeService } from '../../api/services/xet-bao-ve.service';
import { AuthService } from '../../core/auth/auth.service';
import { formatGpa, gomTheoKetLuan, XetBaoVePage } from './xet-bao-ve.page';

function hs(
  maSV: string,
  ketLuan: string | null,
  extra: Partial<XetBaoVeHoSoItem> = {},
): XetBaoVeHoSoItem {
  return {
    svTrongDotId: Number(maSV.replace(/\D/g, '')),
    maSV,
    hoTen: `SV ${maSV}`,
    trangThai: 'CHO_XET',
    ketLuan,
    ...extra,
  };
}

describe('xét bảo vệ – helper', () => {
  it('gom theo kết luận và bỏ hồ sơ chưa xét', () => {
    const nhom = gomTheoKetLuan([
      hs('SV001', 'DUOC_BAO_VE'),
      hs('SV002', 'HOAN_BAO_VE'),
      hs('SV003', 'PHAI_LAM_LAI'),
      hs('SV004', null),
      hs('SV005', 'DUOC_BAO_VE'),
    ]);
    expect(nhom.DUOC_BAO_VE.map((h) => h.maSV)).toEqual(['SV001', 'SV005']);
    expect(nhom.HOAN_BAO_VE.map((h) => h.maSV)).toEqual(['SV002']);
    expect(nhom.PHAI_LAM_LAI.map((h) => h.maSV)).toEqual(['SV003']);
  });

  it('GPA hiển thị 2 chữ số, dấu phẩy', () => {
    expect(formatGpa(1.895)).toBe('1,90');
    expect(formatGpa(2)).toBe('2,00');
    expect(formatGpa(null)).toBe('—');
  });
});

describe('XetBaoVePage', () => {
  let fixture: ComponentFixture<XetBaoVePage>;
  const goi: { chay: unknown[] } = { chay: [] };
  const quyen = signal(['XetDieuKien.Chay']);
  const dsHoSo = [
    hs('SV001', 'DUOC_BAO_VE', {
      k1: true,
      k2: true,
      k3: true,
      k4: true,
      k5: true,
      k6: true,
      gpaTichLuy: 2.4,
    }),
    hs('SV002', 'HOAN_BAO_VE', {
      k5: false,
      canhBaoGpa: 'Lệch GPA chính thức',
      ngayHanHoanBaoVe: '2027-06-30',
    }),
  ];
  const jobDangChay: XetBaoVeJobItem = {
    jobId: 'J1',
    dotId: 1,
    trangThai: 'Enqueued',
    daXuLy: 0,
    tongSo: 2,
    loi: [],
  };

  beforeEach(() => {
    goi.chay = [];
    const dotApi = {
      dotDatnXetBaoVe: (p: unknown) => {
        goi.chay.push(p);
        return of(jobDangChay);
      },
      dotDatnXetBaoVeGanNhat: () => of(null),
      dotDatnTienDoXetBaoVe: () => of({ ...jobDangChay, trangThai: 'Succeeded', daXuLy: 2 }),
    };
    const xetApi = { xetBaoVeHoSoDanhSach: () => of(dsHoSo) };
    TestBed.configureTestingModule({
      imports: [XetBaoVePage],
      providers: [
        provideRouter([]),
        { provide: DotDatnService, useValue: dotApi },
        { provide: XetBaoVeService, useValue: xetApi },
        {
          provide: AuthService,
          useValue: { coQuyen: (...q: string[]) => q.some((x) => quyen().includes(x)) },
        },
      ],
    });
    fixture = TestBed.createComponent(XetBaoVePage);
    fixture.componentRef.setInput('id', 1);
  });

  it('tải kết quả và đếm số hồ sơ mỗi nhóm', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    expect(page.tieuDe('DUOC_BAO_VE', 'Được bảo vệ')).toBe('Được bảo vệ (1)');
    expect(page.tieuDe('HOAN_BAO_VE', 'Hoãn')).toBe('Hoãn (1)');
    expect(page.rowsCua('PHAI_LAM_LAI')).toEqual([]);
  });

  it('chạy xét gọi API job và giữ jobId đang theo dõi', () => {
    fixture.detectChanges();
    fixture.componentInstance.chayXet();
    expect(fixture.componentInstance.job()?.jobId).toBe('J1');
    expect(goi.chay).toEqual([{ id: 1 }]);
  });

  it('mở chi tiết K1–K6 của SV được chọn', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    page.moChiTiet({ id: 2 });
    expect(page.chon()?.maSV).toBe('SV002');
    expect(page.textK(page.chon()?.k5)).toBe('Không đạt');
    expect(page.textK(page.chon()?.k1)).toBe('Chưa xét');
  });
});
