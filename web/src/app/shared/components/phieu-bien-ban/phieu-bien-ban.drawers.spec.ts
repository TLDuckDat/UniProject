import { registerLocaleData } from '@angular/common';
import localeVi from '@angular/common/locales/vi';
import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideNzI18n, vi_VN } from 'ng-zorro-antd/i18n';
import { provideNzIcons } from 'ng-zorro-antd/icon';
import { NzMessageService } from 'ng-zorro-antd/message';
import { of, throwError } from 'rxjs';

import type { BienBanItem } from '../../../api/models/bien-ban-item';
import type { PhieuDiemItem } from '../../../api/models/phieu-diem-item';
import { BienBanService } from '../../../api/services/bien-ban.service';
import { ChamDiemService } from '../../../api/services/cham-diem.service';
import { APP_ICONS } from '../../../core/icons';
import { HoiDongTepService } from './hoi-dong-tep.service';
import { PhieuBienBanDrawers } from './phieu-bien-ban.drawers';

/**
 * Ngăn kéo phiếu / nhập hộ / biên bản dùng chung (thành viên Hội đồng và PĐT): cờ E09 đi đúng vào payload; lưu phiếu cần điểm;
 * nộp xong báo cha tải lại tình trạng; biên bản chỉ hiện thao tác theo chức danh; lỗi nghiệp vụ hiện trong ngăn kéo.
 */
describe('PhieuBienBanDrawers', () => {
  beforeAll(() => registerLocaleData(localeVi));

  let fixture: ComponentFixture<PhieuBienBanDrawers>;
  let goi: unknown[];
  let nopLoi: boolean;

  const phieuMau = {
    diem: 6,
    nhanXet: null,
    svKhongGiaiTrinhDuoc: false,
  } as unknown as PhieuDiemItem;
  const bienBanMau: BienBanItem = {
    lichBaoVeId: 11,
    noiDung: 'Buổi bảo vệ đúng quy chế.',
    chenhLechMax: 2.5,
    nguongChenhLech: 2,
    canChuTichXacNhan: true,
    chuTichXacNhan: false,
    ngayLap: '2026-11-27T08:00:00Z',
  };

  function tao(): PhieuBienBanDrawers {
    TestBed.configureTestingModule({
      imports: [PhieuBienBanDrawers],
      providers: [
        provideNzI18n(vi_VN),
        provideNzIcons(APP_ICONS),
        {
          provide: ChamDiemService,
          useValue: {
            phieuCuaToi: () => of(null),
            phieuLuu: (p: unknown) => {
              goi.push(['luu', p]);
              return of(phieuMau);
            },
            phieuNhapHo: (p: unknown) => {
              goi.push(['nhap-ho', p]);
              return of(phieuMau);
            },
            phieuNop: (p: unknown) => {
              goi.push(['nop', p]);
              return nopLoi
                ? throwError(
                    () =>
                      new HttpErrorResponse({
                        status: 422,
                        error: {
                          title: 'Lỗi',
                          detail: 'Nhận xét bắt buộc khi điểm dưới ngưỡng (E09).',
                          code: 'UPM_E09',
                        },
                      }),
                  )
                : of({ ...phieuMau, daNop: true });
            },
          },
        },
        { provide: BienBanService, useValue: { bienBanLay: () => of(bienBanMau) } },
        { provide: HoiDongTepService, useValue: {} },
        { provide: NzMessageService, useValue: { success: () => undefined } },
      ],
    });
    fixture = TestBed.createComponent(PhieuBienBanDrawers);
    fixture.detectChanges();
    return fixture.componentInstance;
  }

  beforeEach(() => {
    goi = [];
    nopLoi = false;
  });

  afterEach(() => document.querySelectorAll('.cdk-overlay-container').forEach((e) => e.remove()));

  it('lưu nháp phiếu gửi cờ E09 đúng theo công tắc trên form', () => {
    const c = tao();
    c.lichChon.set({ id: 11 });
    c.formPhieu.setValue({ diem: 4, nhanXet: '', svKhongGiaiTrinhDuoc: true });

    c.luuPhieu(false);

    expect(goi).toEqual([
      ['luu', { id: 11, body: { diem: 4, nhanXet: null, svKhongGiaiTrinhDuoc: true } }],
    ]);
  });

  it('chưa nhập điểm thì không gọi API lưu phiếu và báo lỗi', () => {
    const c = tao();
    c.lichChon.set({ id: 11 });
    c.formPhieu.setValue({ diem: null, nhanXet: '', svKhongGiaiTrinhDuoc: false });

    c.luuPhieu(false);

    expect(goi).toEqual([]);
    expect(c.loi()).toBe('Nhập điểm trước khi lưu.');
  });

  it('nhập hộ gửi thành viên, điểm và cờ E09 theo form', () => {
    const c = tao();
    c.lichChon.set({ id: 11 });
    c.formNhapHo.patchValue({
      thanhVienId: 5,
      diem: 4,
      nhanXet: 'Chưa giải trình được số liệu.',
      svKhongGiaiTrinhDuoc: true,
    });

    c.luuNhapHo();

    expect(goi).toEqual([
      [
        'nhap-ho',
        {
          id: 11,
          thanhVienId: 5,
          body: { diem: 4, nhanXet: 'Chưa giải trình được số liệu.', svKhongGiaiTrinhDuoc: true },
        },
      ],
    ]);
  });

  it('nộp phiếu thành công: đóng ngăn kéo và báo cha mã buổi để tải lại tình trạng', () => {
    const c = tao();
    const thayDoi: number[] = [];
    c.daThayDoi.subscribe((id) => thayDoi.push(id));
    c.moPhieu({ id: 11, maSV: '6551019101' });
    c.formPhieu.setValue({ diem: 7, nhanXet: 'Tốt', svKhongGiaiTrinhDuoc: false });

    c.luuPhieu(true);

    expect(goi.map((g) => (g as unknown[])[0])).toEqual(['luu', 'nop']);
    expect(c.drawerPhieu()).toBe(false);
    expect(thayDoi).toEqual([11]);
  });

  it('nộp bị từ chối (E09): lỗi hiện trong ngăn kéo, ngăn kéo vẫn mở', () => {
    nopLoi = true;
    const c = tao();
    c.moPhieu({ id: 11 });
    c.formPhieu.setValue({ diem: 4, nhanXet: '', svKhongGiaiTrinhDuoc: false });

    c.luuPhieu(true);
    fixture.detectChanges();

    expect(c.drawerPhieu()).toBe(true);
    expect(c.loi()).toContain('E09');
    expect(document.body.textContent).toContain('Nhận xét bắt buộc khi điểm dưới ngưỡng');
  });

  it('biên bản theo chức danh: Ủy viên chỉ xem nội dung; Chủ tịch có nút xác nhận, không có nút lưu', async () => {
    const c = tao();
    const nut = () =>
      [...document.querySelectorAll('.ant-drawer-open .ant-drawer-body button')].map((b) =>
        b.textContent?.trim(),
      );

    c.moBienBan({ id: 11 }, { lap: false, xacNhan: false });
    fixture.detectChanges();
    await fixture.whenStable();
    expect(nut()).toEqual(['Tải PDF']);
    expect(document.body.textContent).toContain('Buổi bảo vệ đúng quy chế.');

    c.moBienBan({ id: 11 }, { lap: false, xacNhan: true });
    fixture.detectChanges();
    await fixture.whenStable();
    expect(nut()).toEqual(['Chủ tịch xác nhận', 'Tải PDF']);
  });
});
