import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import type { HoSoLiemChinhChiTietItem } from '../../api/models/ho-so-liem-chinh-chi-tiet-item';
import type { HoSoLiemChinhItem } from '../../api/models/ho-so-liem-chinh-item';
import type { TrangThaiLiemChinh } from '../../api/models/trang-thai-liem-chinh';
import { LiemChinhService } from '../../api/services/liem-chinh.service';
import { LiemChinhChiTietPage } from './liem-chinh-chi-tiet.page';

const HASH = 'a'.repeat(64);

function chiTiet(trangThai: TrangThaiLiemChinh): HoSoLiemChinhChiTietItem {
  const hoSo: HoSoLiemChinhItem = {
    id: 7,
    svTrongDotId: 3,
    dotId: 1,
    maSV: '6551019005',
    hoTen: 'Nguyễn Văn A',
    trangThai,
    hauKiemSauTotNghiep: false,
    ngayMo: '2026-11-18T09:00:00',
    lyDoMo: 'D11: tỉ lệ trùng 99% vượt ngưỡng 20%.',
    ghiNhan: null,
    coViPham: trangThai === 'DaKetLuan' ? true : null,
    ketLuan: trangThai === 'DaKetLuan' ? 'Vi phạm.' : null,
    ngayKetLuan: null,
    fileDinhKemId: null,
  };
  return {
    hoSo,
    phienBan: [
      {
        id: 11,
        soPhienBan: 1,
        loaiBan: 'NopQuyen',
        hashSHA256: HASH,
        ngayNop: '2026-11-10T10:00:00',
        laBanBaoVe: true,
      },
    ],
  };
}

describe('LiemChinhChiTietPage', () => {
  let fixture: ComponentFixture<LiemChinhChiTietPage>;
  let goi: unknown[];

  function taoTrang(trangThai: TrangThaiLiemChinh): void {
    TestBed.configureTestingModule({
      imports: [LiemChinhChiTietPage],
      providers: [
        provideRouter([]),
        {
          provide: LiemChinhService,
          useValue: {
            liemChinhChiTiet: () => of(chiTiet(trangThai)),
            liemChinhGhiNhan: (p: unknown) => {
              goi.push(['ghi-nhan', p]);
              return of(chiTiet(trangThai).hoSo);
            },
            liemChinhKetLuan: (p: unknown) => {
              goi.push(['ket-luan', p]);
              return of(chiTiet('DaKetLuan').hoSo);
            },
          },
        },
      ],
    });
    fixture = TestBed.createComponent(LiemChinhChiTietPage);
    fixture.componentRef.setInput('id', 7);
    fixture.detectChanges();
  }

  beforeEach(() => {
    goi = [];
  });

  it('đang xử lý thì hiện biểu mẫu ghi nhận và kết luận; hiện băm SHA-256 của phiên bản', () => {
    taoTrang('DangXuLy');
    expect(fixture.componentInstance.dangXuLy()).toBe(true);
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Lưu ghi nhận');
    expect(text).toContain('Lưu kết luận');
    expect(text).toContain(HASH);
  });

  it('đã kết luận thì ẩn biểu mẫu và hiện kết luận', () => {
    taoTrang('DaKetLuan');
    expect(fixture.componentInstance.dangXuLy()).toBe(false);
    const text = fixture.nativeElement.textContent as string;
    expect(text).not.toContain('Lưu kết luận');
    expect(text).toContain('Vi phạm liêm chính');
  });

  it('ghi nhận rỗng không gọi API; có nội dung thì gửi đã cắt khoảng trắng', () => {
    taoTrang('DangXuLy');
    const page = fixture.componentInstance;
    page.ghiNhan();
    expect(goi).toEqual([]);
    page.formGhiNhan.controls.noiDung.setValue('  Đã đối chiếu.  ');
    page.ghiNhan();
    expect(goi).toEqual([['ghi-nhan', { id: 7, body: { noiDung: 'Đã đối chiếu.' } }]]);
  });

  it('kết luận cần nội dung; mặc định là vi phạm và gửi đúng cờ', () => {
    taoTrang('DangXuLy');
    const page = fixture.componentInstance;
    page.ketLuan();
    expect(goi).toEqual([]);
    page.formKetLuan.controls.ketLuan.setValue('Vi phạm liêm chính học thuật.');
    page.ketLuan();
    expect(goi).toEqual([
      ['ket-luan', { id: 7, body: { coViPham: true, ketLuan: 'Vi phạm liêm chính học thuật.' } }],
    ]);
  });
});
