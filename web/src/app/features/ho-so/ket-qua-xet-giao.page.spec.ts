import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { of } from 'rxjs';

import type { BangDiemVaDieuKienCuaToiItem } from '../../api/models/bang-diem-va-dieu-kien-cua-toi-item';
import type { HoSoCuaToiDongThoiGianItem } from '../../api/models/ho-so-cua-toi-dong-thoi-gian-item';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import { HoSoCuaToiService } from '../../api/services/ho-so-cua-toi.service';
import { KetQuaXetGiaoPage } from './ket-qua-xet-giao.page';

const bangDiemMau: BangDiemVaDieuKienCuaToiItem = {
  sinhVienId: 1,
  maSV: '6551071021',
  hoTen: 'Huỳnh Đức Đạt',
  khoaHoc: 65,
  maCTDT: '7480201',
  tenCTDT: 'Cử nhân Công nghệ thông tin',
  tongTCYeuCau: 138,
  tongTCDaHoc: 74,
  tongTCDaTichLuy: 74,
  tcNoMonDaHoc: 0,
  tcChuaTichLuy: 47,
  maxTCChuaTichLuy: 10,
  gpaTichLuyHe10: 8.17,
  gpaTichLuyHe4: 3.36,
  gpaBaoVeMin: 1.9,
  gpaTotNghiepMin: 1.9,
  maRuleSet: 'UTC-2026',
  kyXetThamChieu: '2025.2',
  duDieuKienLamDATN: false,
  ketLuanLamDATN: 'KHONG_DU_DK',
  lyDoLamDATN: 'Tổng tín chỉ chưa tích lũy 47 > ngưỡng 10.',
  coLamDATN: [],
  dieuKienLamDATN: [
    {
      maLuat: 'G1',
      tenDieuKien: 'G1 · Kỷ luật & trách nhiệm hình sự',
      dat: true,
      lyDo: 'Không bị truy cứu TNHS, không đang bị đình chỉ học tập.',
    },
    {
      maLuat: 'G3',
      tenDieuKien: 'G3 · Tín chỉ chưa tích lũy (≤ 10 TC)',
      dat: false,
      lyDo: 'Tổng tín chỉ chưa tích lũy 47 > ngưỡng 10.',
    },
  ],
  duDieuKienBaoVeHocTap: false,
  ketLuanBaoVe: 'CHUA_DU_DK_BAO_VE',
  lyDoBaoVe: 'Còn thiếu học phần theo CTĐT.',
  dieuKienBaoVe: [
    {
      maLuat: 'K5',
      tenDieuKien: 'K5 · GPA tích lũy hệ 4 đạt ngưỡng (≥ 1,90)',
      dat: true,
      lyDo: 'GPA tích lũy 3,36 ≥ 1,90.',
    },
  ],
  hocPhanChuaTichLuy: [],
  hocKys: [
    {
      hocKy: '2025.2',
      tenHocKy: 'HỌC KỲ 2 NĂM HỌC 2025-2026',
      tongTC: 20,
      tongTCTinhDiem: 19,
      diemTBHe10: 7.97,
      diemTBHe4: 3.17,
      monHocs: [
        {
          stt: 1,
          maHP: 'U2-CNJ',
          tenHP: 'Công nghệ Java',
          soTC: 3,
          loaiHP: 'Thuong',
          tinhDiem: true,
          lanHoc: 1,
          diem10: 9.4,
          diemChu: 'A',
          diem4: 3.8,
          trangThaiDiem: 'Dat',
        },
      ],
    },
  ],
};

const hoSo: HoSoCuaToiXetGiaoItem = {
  svTrongDotId: 7,
  dotId: 1,
  maDot: 'D2026-1',
  tenDot: 'Đợt ĐATN HK1 2026-2027',
  maCTDT: '7580205',
  tenCTDT: 'Kỹ thuật xây dựng',
  trangThai: 'CHO_XET',
  daCoQuyetDinhGiao: false,
  coTheKhieuNai: true,
  ketQuaMoiNhat: {
    id: 1,
    loaiXet: 'Giao',
    maRuleSet: 'UTC-2021',
    ruleVersion: 'UTC-2021',
    thoiDiemXet: '2026-11-09T03:00:00Z',
    ketQua: 'DU_DK',
    maNgoaiLe: 'A01',
    tcChuaTichLuy: 6,
    maxTCChuaTichLuy: 10,
    co: ['NO_TIN_CHI'],
    chiTiets: [],
  },
  khieuNai: [
    {
      id: 3,
      svTrongDotId: 7,
      maSV: '6551019001',
      hoTen: 'Nguyễn Văn An',
      noiDung: 'Đề nghị xét lại.',
      ngayGui: '2026-11-09T04:00:00Z',
      trangThai: 'TuChoi',
      ketQuaXuLy: 'Điểm chưa cập nhật.',
    },
  ],
};

const dongThoiGian: HoSoCuaToiDongThoiGianItem = {
  svTrongDotId: 7,
  maDot: 'D2026-1',
  tenDot: 'Đợt ĐATN HK1 2026-2027',
  trangThai: 'CHO_XET',
  suKien: [
    {
      thoiDiem: '2026-11-01T02:00:00Z',
      loai: 'TrangThai',
      ma: 'CHO_XET',
      trangThai: null,
      chiTiet: null,
    },
    {
      thoiDiem: '2026-11-02T02:00:00Z',
      loai: 'Quyen',
      ma: 'BanCuoi',
      trangThai: null,
      chiTiet: 'Phiên bản 1',
    },
    {
      thoiDiem: '2026-11-09T04:00:00Z',
      loai: 'DonTu',
      ma: 'KhieuNaiXetGiao',
      trangThai: 'TuChoi',
      chiTiet: 'Điểm chưa cập nhật.',
    },
  ],
};

describe('KetQuaXetGiaoPage', () => {
  beforeAll(() => registerLocaleData(localeVi));

  function setup(
    items: HoSoCuaToiXetGiaoItem[],
    bangDiem: BangDiemVaDieuKienCuaToiItem | null = bangDiemMau,
  ) {
    const api = {
      hoSoCuaToiXetGiao: vi.fn(() => of(items)),
      hoSoCuaToiBangDiem: vi.fn(() => of(bangDiem as BangDiemVaDieuKienCuaToiItem)),
      hoSoCuaToiKhieuNaiXetGiao: vi.fn(() => of({ donTuId: 9 })),
      hoSoCuaToiDongThoiGian: vi.fn(() => of(dongThoiGian)),
    };
    TestBed.configureTestingModule({
      imports: [KetQuaXetGiaoPage],
      providers: [
        provideRouter([]),
        provideNzIconsTesting(),
        { provide: HoSoCuaToiService, useValue: api },
      ],
    });
    return { fixture: TestBed.createComponent(KetQuaXetGiaoPage), api };
  }

  it('hiển thị kết quả, cờ nợ TC, phản hồi khiếu nại và nút khiếu nại', async () => {
    const { fixture } = setup([hoSo]);
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Đợt ĐATN HK1 2026-2027');
    expect(text).toContain('Đủ điều kiện');
    expect(text).toContain('Còn nợ tín chỉ');
    expect(text).toContain('Điểm chưa cập nhật.');
    expect(text).toContain('Khiếu nại kết quả');
  });

  it('không cho khiếu nại khi đã có quyết định giao', async () => {
    const { fixture } = setup([{ ...hoSo, daCoQuyetDinhGiao: true, coTheKhieuNai: false }]);
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(text).toContain('Đã có quyết định giao ĐATN.');
    expect(text).not.toContain('Khiếu nại kết quả');
  });

  it('xem dòng thời gian: tải một lần, hiện trạng thái, đơn từ và nộp quyển, rồi ẩn/hiện', async () => {
    const { fixture, api } = setup([hoSo]);
    await fixture.whenStable();
    const nut = () =>
      [...(fixture.nativeElement as HTMLElement).querySelectorAll('button')].find((b) =>
        /dòng thời gian/.test(b.textContent ?? ''),
      ) as HTMLButtonElement;

    nut().click();
    await fixture.whenStable();
    expect(api.hoSoCuaToiDongThoiGian).toHaveBeenCalledWith({ svTrongDotId: 7 });
    let text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Dòng thời gian hồ sơ');
    expect(text).toContain('Nộp Bản cuối');
    expect(text).toContain('Phiên bản 1');
    expect(text).toContain('Từ chối');
    expect(text).toContain('Điểm chưa cập nhật.');

    nut().click();
    await fixture.whenStable();
    text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).not.toContain('Dòng thời gian hồ sơ');

    nut().click();
    await fixture.whenStable();
    expect(api.hoSoCuaToiDongThoiGian).toHaveBeenCalledTimes(1);
  });

  it('chưa có hồ sơ → thông báo trống nhưng vẫn hiển thị bảng điểm & tự kiểm tra điều kiện', async () => {
    const { fixture } = setup([]);
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Bạn chưa có hồ sơ trong đợt ĐATN nào.');
    expect(text).toContain('Huỳnh Đức Đạt');
    expect(text).toContain('HỌC KỲ 2 NĂM HỌC 2025-2026');
    expect(text).toContain('Công nghệ Java');
    expect(text).toContain('7.97');
    expect(text).toContain('3.17');
  });

  it('chuyển đổi qua lại giữa 3 tab Hồ sơ đợt ĐATN, Tự kiểm tra điều kiện và Bảng điểm', async () => {
    const { fixture } = setup([hoSo]);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    const tabs = [...el.querySelectorAll<HTMLButtonElement>('[role="tab"]')];
    const panels = [...el.querySelectorAll<HTMLElement>('[role="tabpanel"]')];

    expect(tabs).toHaveLength(3);
    expect(tabs[0].getAttribute('aria-selected')).toBe('true');
    expect(panels[0].hidden).toBe(false);
    expect(panels[1].hidden).toBe(true);
    expect(panels[2].hidden).toBe(true);

    tabs[1].click();
    await fixture.whenStable();
    expect(tabs[1].getAttribute('aria-selected')).toBe('true');
    expect(panels[0].hidden).toBe(true);
    expect(panels[1].hidden).toBe(false);

    tabs[2].click();
    await fixture.whenStable();
    expect(tabs[2].getAttribute('aria-selected')).toBe('true');
    expect(panels[1].hidden).toBe(true);
    expect(panels[2].hidden).toBe(false);
  });
});
