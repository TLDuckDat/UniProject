import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import type { CaBaoVeItem } from '../../api/models/ca-bao-ve-item';
import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { PhongBaoVeService } from '../../api/services/phong-bao-ve.service';
import { LichBaoVeTaiService } from './lich-bao-ve-tai.service';
import { suatTuGoiY, Suat, XepLichPage, xungDot } from './xep-lich.page';

function suat(extra: Partial<Suat>): Suat {
  return {
    ngayBaoVe: '2027-01-10',
    ca: 1,
    phongBaoVeId: 1,
    hoiDongId: 1,
    svTrongDotId: 101,
    maSV: 'SV101',
    hoTen: 'SV 101',
    maHD: 'HD-1',
    moi: true,
    ...extra,
  };
}

describe('xếp lịch – kiểm xung đột phía client', () => {
  const gv: Record<number, number[]> = { 1: [10, 11], 2: [20, 11] };

  it('cùng phòng, cùng ca, khác HĐ → xung đột phòng', () => {
    const a = suat({ hoiDongId: 1, svTrongDotId: 1 });
    const b = suat({ hoiDongId: 2, svTrongDotId: 2, maHD: 'HD-2' });
    expect(xungDot(b, [a, b], gv)).toBe('Phòng đã có Hội đồng khác trong ca này');
  });

  it('cùng HĐ dùng hai phòng trong cùng ca → xung đột', () => {
    const a = suat({ phongBaoVeId: 1, svTrongDotId: 1 });
    const b = suat({ phongBaoVeId: 2, svTrongDotId: 2 });
    expect(xungDot(b, [a, b], gv)).toBe('Hội đồng này đã dùng phòng khác trong ca này');
  });

  it('HĐ khác có chung giảng viên trong ca → xung đột GV', () => {
    const a = suat({ hoiDongId: 1, phongBaoVeId: 1, svTrongDotId: 1 });
    const b = suat({ hoiDongId: 2, phongBaoVeId: 2, svTrongDotId: 2 });
    expect(xungDot(b, [a, b], gv)).toBe('Có giảng viên trùng lịch với Hội đồng khác trong ca này');
  });

  it('khác ca thì không xung đột', () => {
    const a = suat({ ca: 1, hoiDongId: 1, svTrongDotId: 1 });
    const b = suat({ ca: 2, hoiDongId: 2, svTrongDotId: 2 });
    expect(xungDot(b, [a, b], gv)).toBeNull();
  });

  it('suất gợi ý chuyển thành suất xếp thử (moi = true)', () => {
    const l: LichBaoVeItem = {
      id: 0,
      ca: 2,
      hoTen: 'A',
      hoiDongId: 3,
      maHD: 'HD-3',
      maSV: 'SV1',
      ngayBaoVe: '2027-01-11',
      phongBaoVeId: 4,
      svTrongDotId: 5,
      tenPhong: 'P.1',
      thuTu: 1,
      trangThai: 'DuKien',
      coMinhChungChoDuyet: false,
    };
    expect(suatTuGoiY(l)).toMatchObject({ moi: true, ca: 2, hoiDongId: 3, svTrongDotId: 5 });
  });
});

describe('XepLichPage', () => {
  let fixture: ComponentFixture<XepLichPage>;
  let luuGoi: unknown[];
  let caLuuGoi: unknown[];
  let caMau: CaBaoVeItem[];
  let lichMau: LichBaoVeItem[];
  const hd1: HoiDongItem = {
    id: 1,
    dotId: 1,
    khoaId: 1,
    maHD: 'HD-1',
    tenHD: 'Hội đồng 1',
    hinhThuc: 'TrucTiep',
    trangThai: 'DaDuyet',
    canhBao: [],
    kiemTra: [],
    thanhViens: [
      {
        id: 1,
        giangVienId: 10,
        hoTen: 'A',
        chucDanh: 'ChuTich',
        coMat: false,
        dangHieuLuc: true,
        dongYTrucTuyen: null,
      },
    ],
  };

  beforeEach(() => {
    luuGoi = [];
    caLuuGoi = [];
    caMau = [];
    lichMau = [];
    const lichApi = {
      lichBaoVeDanhSach: () => of(lichMau),
      lichBaoVeSinhVienChoXep: () => of([{ id: 101, maSV: 'SV101', hoTen: 'SV 101' }]),
      lichBaoVeLuu: (p: unknown) => {
        luuGoi.push(p);
        return of([] as LichBaoVeItem[]);
      },
      lichBaoVeGoiY: () => of({ suats: [], chuaXep: [] }),
      caBaoVeDanhSach: () => of(caMau),
      caBaoVeLuu: (p: { body: { cac: CaBaoVeItem[] } }) => {
        caLuuGoi.push(p);
        return of(p.body.cac);
      },
    };
    TestBed.configureTestingModule({
      imports: [XepLichPage],
      providers: [
        provideRouter([]),
        { provide: LichBaoVeService, useValue: lichApi },
        { provide: HoiDongService, useValue: { hoiDongDanhSach: () => of([hd1]) } },
        {
          provide: DotDatnService,
          useValue: {
            dotDatnLay: () => of({ id: 1, coSoId: 1 }),
          },
        },
        {
          provide: PhongBaoVeService,
          useValue: {
            phongBaoVeDanhSach: () =>
              of([{ id: 1, coSoId: 1, tenPhong: 'P.101', sucChua: 30, conSuDung: true }]),
          },
        },
        { provide: LichBaoVeTaiService, useValue: { taiPdfHoiDong: () => of(new Blob()) } },
      ],
    });
    fixture = TestBed.createComponent(XepLichPage);
    fixture.componentRef.setInput('id', 1);
  });

  it('thả SV chờ vào ô khi đã chọn HĐ, rồi lưu đúng suất mới', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    expect(page.choXep().map((s) => s.maSV)).toEqual(['SV101']);
    page.hdXep.set(1);
    page.ngay.set('2027-01-10');
    page.thuXep.set([suat({ svTrongDotId: 101, maSV: 'SV101' })]);
    expect(page.choXep().length).toBe(0);

    page.luu();
    expect(luuGoi).toEqual([
      {
        dotId: 1,
        body: {
          suats: [
            {
              ca: 1,
              hoiDongId: 1,
              ngayBaoVe: '2027-01-10',
              phongBaoVeId: 1,
              svTrongDotId: 101,
              thuTu: 1,
            },
          ],
        },
      },
    ]);
  });

  it('không cho lưu khi còn suất xung đột', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    page.thuXep.set([
      suat({ svTrongDotId: 101, hoiDongId: 1, phongBaoVeId: 1 }),
      suat({ svTrongDotId: 102, hoiDongId: 2, phongBaoVeId: 1, maSV: 'SV102' }),
    ]);
    expect(page.xungDotThu().length).toBe(2);
    page.luu();
    expect(luuGoi.length).toBe(0);
    expect(page.loi()).toBe('Còn suất xung đột. Sửa trước khi lưu.');
  });

  it('lưới không ẩn suất đã lưu ở ca cao hơn số ca mặc định (đợt chưa cấu hình giờ ca)', () => {
    lichMau = [
      {
        id: 7,
        ca: 3,
        coMinhChungChoDuyet: false,
        hoTen: 'SV 111',
        hoiDongId: 2,
        maHD: 'HD-B',
        maSV: '6551019111',
        ngayBaoVe: '2026-11-29',
        phongBaoVeId: 1,
        svTrongDotId: 111,
        tenPhong: 'P.101',
        thuTu: 1,
        trangThai: 'DuKien',
      } as LichBaoVeItem,
    ];
    fixture.detectChanges();
    const page = fixture.componentInstance;
    expect(page.soCa()).toBe(2);
    expect(page.caList()).toEqual([1, 2, 3]);
  });

  it('hiển thị giờ đã cấu hình của từng ca trên lưới và đặt số ca theo cấu hình', () => {
    caMau = [
      { ca: 1, gioBatDau: '07:30:00', gioKetThuc: '09:30:00' },
      { ca: 2, gioBatDau: '09:45:00', gioKetThuc: '11:45:00' },
    ];
    fixture.detectChanges();
    const page = fixture.componentInstance;
    expect(page.soCa()).toBe(2);
    expect(page.gioCa(1)).toBe('07:30 – 09:30');
    expect(page.gioCa(2)).toBe('09:45 – 11:45');
  });

  it('lưu giờ các ca gửi đúng định dạng HH:mm:ss và đóng hộp cấu hình', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    page.soCa.set(1);
    page.moDrawerCa();
    page.formCa.controls.cac.at(0).patchValue({ gioBatDau: '07:30', gioKetThuc: '09:30' });
    page.luuCa();
    expect(caLuuGoi).toEqual([
      { dotId: 1, body: { cac: [{ ca: 1, gioBatDau: '07:30:00', gioKetThuc: '09:30:00' }] } },
    ]);
    expect(page.drawerCa()).toBe(false);
    expect(page.gioCa(1)).toBe('07:30 – 09:30');
  });

  it('không gửi khi còn ca thiếu giờ', () => {
    fixture.detectChanges();
    const page = fixture.componentInstance;
    page.soCa.set(1);
    page.moDrawerCa();
    page.luuCa();
    expect(caLuuGoi.length).toBe(0);
    expect(page.loi()).toBe('Nhập đủ giờ bắt đầu và giờ kết thúc cho mọi ca.');
  });
});
