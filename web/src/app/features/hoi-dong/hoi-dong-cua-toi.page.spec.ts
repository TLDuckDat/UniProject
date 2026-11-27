import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { provideNzIcons } from 'ng-zorro-antd/icon';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of } from 'rxjs';

import type { HoiDongCuaToiItem } from '../../api/models/hoi-dong-cua-toi-item';
import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import type { PhieuDiemItem } from '../../api/models/phieu-diem-item';
import { BienBanService } from '../../api/services/bien-ban.service';
import { ChamDiemService } from '../../api/services/cham-diem.service';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { AuthService } from '../../core/auth/auth.service';
import { APP_ICONS } from '../../core/icons';
import { HoiDongTepService } from '../../shared/components/phieu-bien-ban/hoi-dong-tep.service';
import { HoiDongCuaToiPage } from './hoi-dong-cua-toi.page';

function hoiDong(
  id: number,
  trangThai: HoiDongCuaToiItem['hoiDong']['trangThai'],
  chucDanh: HoiDongCuaToiItem['chucDanhCuaToi'],
  coMat = true,
): HoiDongCuaToiItem {
  return {
    hoiDong: {
      id,
      dotId: 1,
      khoaId: 1,
      maHD: `HD-${id}`,
      tenHD: `Hội đồng ${id}`,
      hinhThuc: 'TrucTiep',
      trangThai,
      soQuyetDinh: 'QĐ-01',
      thanhViens: [
        {
          id: 1,
          giangVienId: 1,
          hoTen: 'GV Chủ tịch',
          chucDanh: 'ChuTich',
          coMat: true,
          dangHieuLuc: true,
        },
        {
          id: 2,
          giangVienId: 2,
          hoTen: 'GV Thư ký',
          chucDanh: 'ThuKy',
          coMat: true,
          dangHieuLuc: true,
        },
        {
          id: 3,
          giangVienId: 3,
          hoTen: 'GV Ủy viên',
          chucDanh: 'UyVien',
          coMat: coMat,
          dangHieuLuc: true,
        },
      ],
      kiemTra: [],
      canhBao: [],
    },
    tenDot: 'Đợt HK1 2026-2027',
    thanhVienIdCuaToi: chucDanh === 'ChuTich' ? 1 : chucDanh === 'ThuKy' ? 2 : 3,
    chucDanhCuaToi: chucDanh,
    coMatCuaToi: coMat,
  };
}

function lich(id: number, hoiDongId: number): LichBaoVeItem {
  return {
    id,
    hoiDongId,
    maHD: `HD-${hoiDongId}`,
    svTrongDotId: id,
    maSV: `65510191${id}`,
    hoTen: `Sinh viên ${id}`,
    phongBaoVeId: 1,
    tenPhong: 'P.101',
    ngayBaoVe: '2026-11-29',
    ca: 1,
    thuTu: 1,
    trangThai: 'DuKien',
    coMinhChungChoDuyet: false,
  };
}

/**
 * «Hội đồng & bảo vệ»: thao tác hiện theo chức danh và trạng thái Hội đồng; vắng mặt thì không chấm; khu quản lý theo đợt
 * chỉ hiện khi có quyền quản lý; giảng viên chưa thuộc Hội đồng nào thấy thông báo rỗng.
 */
describe('HoiDongCuaToiPage', () => {
  beforeAll(() => registerLocaleData(localeVi));

  let goiDot: number;

  function tao(opts: {
    ds: HoiDongCuaToiItem[];
    lich?: LichBaoVeItem[];
    quyen?: string[];
    vaiTro?: string[];
    phieu?: PhieuDiemItem | null;
  }) {
    goiDot = 0;
    TestBed.configureTestingModule({
      imports: [HoiDongCuaToiPage],
      providers: [
        provideRouter([]),
        provideNzI18n(vi_VN),
        provideNzIcons(APP_ICONS),
        { provide: HoiDongService, useValue: { hoiDongCuaToi: () => of(opts.ds) } },
        { provide: LichBaoVeService, useValue: { lichBaoVeCuaToi: () => of(opts.lich ?? []) } },
        {
          provide: ChamDiemService,
          useValue: {
            phieuTinhTrang: ({ id }: { id: number }) =>
              of({ lichBaoVeId: id, soDaNop: 1, soThanhVienCoMat: 3 }),
            phieuCuaToi: () => of(opts.phieu ?? null),
          },
        },
        {
          provide: DotDatnService,
          useValue: {
            dotDatnDanhSach: () => {
              goiDot++;
              return of({
                items: [
                  {
                    id: 7,
                    maDot: 'DOT-7',
                    tenDot: 'Đợt 7',
                    namHoc: '2026-2027',
                    hocKy: 1,
                    trangThai: 'DangChay',
                  },
                ],
                total: 1,
                page: 1,
                pageSize: 50,
              });
            },
          },
        },
        { provide: BienBanService, useValue: {} },
        { provide: HoiDongTepService, useValue: {} },
        { provide: NzMessageService, useValue: { success: () => undefined } },
        {
          provide: AuthService,
          useValue: {
            coQuyen: (...q: string[]) => q.some((x) => (opts.quyen ?? []).includes(x)),
            coVaiTro: (...v: string[]) => v.some((x) => (opts.vaiTro ?? ['GiangVien']).includes(x)),
          },
        },
      ],
    });
    const f = TestBed.createComponent(HoiDongCuaToiPage);
    f.detectChanges();
    return f;
  }

  const nutTrongDong = (el: HTMLElement, maSV: string) =>
    [...el.querySelectorAll('tr')]
      .find((tr) => tr.textContent?.includes(maSV))
      ?.querySelectorAll('td.thao-tac button') ?? [];
  const tenNut = (el: HTMLElement, maSV: string) =>
    [...nutTrongDong(el, maSV)].map((b) => b.textContent?.trim());

  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((e) => e.remove()));

  it('Thư ký, Hội đồng đang mở phiên: Chấm phiếu, Nhập hộ, Biên bản; hiện tình trạng phiếu', () => {
    const f = tao({ ds: [hoiDong(10, 'DaMoPhien', 'ThuKy')], lich: [lich(1, 10)] });
    const el = f.nativeElement as HTMLElement;

    expect(tenNut(el, '655101911')).toEqual(['Chấm phiếu', 'Nhập hộ', 'Biên bản']);
    expect(el.textContent).toContain('1 / 3');
    expect(el.textContent).toContain('Tôi: Thư ký');
    expect(el.textContent).toContain('Chưa chấm');
  });

  it('Ủy viên vắng mặt: không chấm phiếu, không nhập hộ, vẫn xem biên bản', () => {
    const f = tao({ ds: [hoiDong(10, 'DaMoPhien', 'UyVien', false)], lich: [lich(1, 10)] });
    const el = f.nativeElement as HTMLElement;

    expect(tenNut(el, '655101911')).toEqual(['Biên bản']);
    expect(el.textContent).toContain('Vắng mặt');
  });

  it('phiếu đã nộp: nút đổi thành «Xem phiếu», hiện điểm định dạng vi', () => {
    const f = tao({
      ds: [hoiDong(10, 'DaMoPhien', 'UyVien')],
      lich: [lich(1, 10)],
      phieu: {
        daNop: true,
        diem: 7.5,
        lichBaoVeId: 1,
        nhapHo: false,
        svKhongGiaiTrinhDuoc: false,
        thanhVienHoiDongId: 3,
      },
    });
    const el = f.nativeElement as HTMLElement;

    expect(tenNut(el, '655101911')).toEqual(['Xem phiếu', 'Biên bản']);
    expect(el.textContent).toContain('Đã nộp · 7,5');
  });

  it('Hội đồng chưa mở phiên: không có thao tác chấm điểm, có gợi ý bước tiếp theo', () => {
    const f = tao({ ds: [hoiDong(10, 'DaDuyet', 'ChuTich')], lich: [lich(1, 10)] });
    const el = f.nativeElement as HTMLElement;

    expect(tenNut(el, '655101911')).toEqual([]);
    expect(el.textContent).toContain('Chờ mở phiên bảo vệ');
  });

  it('giảng viên chưa thuộc Hội đồng nào: thông báo rỗng, không tải danh sách đợt', () => {
    const f = tao({ ds: [] });
    const el = f.nativeElement as HTMLElement;

    expect(el.textContent).toContain('Bạn chưa là thành viên Hội đồng nào');
    expect(el.textContent).not.toContain('Quản lý Hội đồng theo đợt');
    expect(goiDot).toBe(0);
  });

  it('Giáo vụ (quyền LichBaoVe.QuanLy, không phải giảng viên): chỉ khu quản lý, có lối Hội đồng / Xếp lịch / Phiên bảo vệ', () => {
    const f = tao({ ds: [], quyen: ['LichBaoVe.QuanLy'], vaiTro: ['GiaoVu'] });
    f.detectChanges();
    const el = f.nativeElement as HTMLElement;

    expect(goiDot).toBe(1);
    expect(el.textContent).not.toContain('Hội đồng tôi tham gia');
    const links = [...el.querySelectorAll('td.thao-tac a')].map((a) => a.textContent?.trim());
    expect(links).toEqual(['Hội đồng', 'Xếp lịch', 'Phiên bảo vệ']);
  });

  it('Lãnh đạo Khoa (HoiDong.DeXuat): khu quản lý chỉ có lối Hội đồng', () => {
    const f = tao({ ds: [], quyen: ['HoiDong.DeXuat'], vaiTro: ['LanhDaoKhoa'] });
    f.detectChanges();
    const el = f.nativeElement as HTMLElement;

    const links = [...el.querySelectorAll('td.thao-tac a')].map((a) => a.textContent?.trim());
    expect(links).toEqual(['Hội đồng']);
  });
});
