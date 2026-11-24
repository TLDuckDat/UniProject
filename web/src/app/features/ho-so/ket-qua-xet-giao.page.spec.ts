import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { TestBed } from '@angular/core/testing';
import { provideNzIconsTesting } from 'ng-zorro-antd/icon/testing';
import { of } from 'rxjs';

import type { HoSoCuaToiDongThoiGianItem } from '../../api/models/ho-so-cua-toi-dong-thoi-gian-item';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import { HoSoCuaToiService } from '../../api/services/ho-so-cua-toi.service';
import { KetQuaXetGiaoPage } from './ket-qua-xet-giao.page';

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

  function setup(items: HoSoCuaToiXetGiaoItem[]) {
    const api = {
      hoSoCuaToiXetGiao: vi.fn(() => of(items)),
      hoSoCuaToiKhieuNaiXetGiao: vi.fn(() => of({ donTuId: 9 })),
      hoSoCuaToiDongThoiGian: vi.fn(() => of(dongThoiGian)),
    };
    TestBed.configureTestingModule({
      imports: [KetQuaXetGiaoPage],
      providers: [provideNzIconsTesting(), { provide: HoSoCuaToiService, useValue: api }],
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

  it('chưa có hồ sơ → thông báo trống', async () => {
    const { fixture } = setup([]);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Bạn chưa có hồ sơ trong đợt ĐATN nào.',
    );
  });
});
