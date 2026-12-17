import { DatePipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzSpinModule } from 'ng-zorro-antd/spin';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, forkJoin, of } from 'rxjs';

import type { DotDatnItem } from '../../api/models/dot-datn-item';
import type { HoiDongCuaToiItem } from '../../api/models/hoi-dong-cua-toi-item';
import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import type { PhieuDiemItem } from '../../api/models/phieu-diem-item';
import type { ThanhVienHoiDongItem } from '../../api/models/thanh-vien-hoi-dong-item';
import type { TinhTrangPhieuItem } from '../../api/models/tinh-trang-phieu-item';
import { ChamDiemService } from '../../api/services/cham-diem.service';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { AuthService } from '../../core/auth/auth.service';
import { Quyen } from '../../core/auth/quyen';
import { HoiDongTepService } from '../../shared/components/phieu-bien-ban/hoi-dong-tep.service';
import {
  PhieuBienBanDrawers,
  TEN_CHUC_DANH,
} from '../../shared/components/phieu-bien-ban/phieu-bien-ban.drawers';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { luuTepVeMay } from '../../shared/tep/tai-tep';
import { nhanTrangThaiDot } from '../dot-datn/dot-datn-nhan';

type MauTag = 'default' | 'blue' | 'green' | 'orange' | 'purple' | 'red';

/** Trạng thái Hội đồng nhìn từ phía thành viên: đang ở bước nào, mình làm được gì. */
export function nhanTrangThaiHoiDong(ma: string): { label: string; color: MauTag; goiY: string } {
  switch (ma) {
    case 'Nhap':
      return {
        label: 'Nháp',
        color: 'default',
        goiY: 'Chờ Phòng Đào tạo ghi nhận quyết định thành lập.',
      };
    case 'DaDuyet':
      return {
        label: 'Đã có QĐ',
        color: 'blue',
        goiY: 'Chờ mở phiên bảo vệ (Phòng Đào tạo / Giáo vụ điểm danh thành viên).',
      };
    case 'DaMoPhien':
      return {
        label: 'Đang mở phiên',
        color: 'green',
        goiY: 'Thành viên có mặt chấm và nộp phiếu; Thư ký lập biên bản; Chủ tịch xác nhận chênh lệch.',
      };
    case 'DaChot':
      return { label: 'Đã chốt điểm', color: 'purple', goiY: 'Điểm đã chốt, phiếu khóa.' };
    default:
      return { label: ma, color: 'default', goiY: '' };
  }
}

const TEN_TRANG_THAI_LICH: Record<string, string> = {
  DuKien: 'Dự kiến',
  DaBaoVe: 'Đã bảo vệ',
  VangCoLyDo: 'Vắng có lý do',
  VangKhongLyDo: 'Vắng không lý do',
  BaoVeBu: 'Bảo vệ bù',
};

/** Quyền vào các trang quản lý trong đợt (khớp `dot-datn.routes.ts`). */
const QUAN_LY_HOI_DONG = [
  Quyen.DotQuanLy,
  Quyen.XetDieuKienChay,
  Quyen.LichBaoVeQuanLy,
  Quyen.HoiDongDeXuat,
];
const QUAN_LY_LICH = [Quyen.DotQuanLy, Quyen.XetDieuKienChay, Quyen.LichBaoVeQuanLy];

/**
 * «Hội đồng & bảo vệ»: (1) Hội đồng tôi tham gia – mỗi Hội đồng một thẻ: trạng thái, chức danh của tôi, thành viên, các buổi
 * bảo vệ với tình trạng phiếu; thao tác theo chức danh (chấm phiếu khi có mặt, Thư ký nhập hộ và lập biên bản, Chủ tịch xác
 * nhận); (2) quản lý theo đợt cho Lãnh đạo Khoa / Giáo vụ (lối vào trang Hội đồng, xếp lịch, phiên bảo vệ của đợt).
 * Giao diện chỉ ẩn/hiện; server kiểm lại tư cách thành viên và chức danh ở mọi thao tác.
 */
@Component({
  selector: 'app-hoi-dong-cua-toi-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    NzAlertModule,
    NzButtonModule,
    NzSpinModule,
    NzTagModule,
    CoQuyenDirective,
    PhieuBienBanDrawers,
    SvgIconComponent,
  ],
  template: `
    <h1>Hội đồng &amp; bảo vệ</h1>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" class="khoi" />
    }

    @if (coQuanLy() && coThanhVien()) {
      <nav class="upm-subtabs" role="tablist" aria-label="Các mục Hội đồng và bảo vệ">
        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabDangXem() === 'cua-toi'"
          [attr.aria-selected]="tabDangXem() === 'cua-toi'"
          (click)="tabCon.set('cua-toi')"
        >
          <span>1. Hội đồng tôi tham gia</span>
          <span class="upm-tab-badge" [class.upm-tab-badge--calm]="dsHoiDong().length === 0">
            {{ dsHoiDong().length }}
          </span>
        </button>

        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabDangXem() === 'quan-ly'"
          [attr.aria-selected]="tabDangXem() === 'quan-ly'"
          (click)="tabCon.set('quan-ly')"
        >
          <span>2. Quản lý Hội đồng theo đợt</span>
          <span class="upm-tab-badge upm-tab-badge--calm">{{ dsDot().length }}</span>
        </button>
      </nav>
    }

    @if (coQuanLy()) {
      <section
        class="khoi"
        aria-labelledby="tieu-de-quan-ly"
        [hidden]="coThanhVien() && tabDangXem() !== 'quan-ly'"
      >
        <h2 id="tieu-de-quan-ly">Quản lý Hội đồng theo đợt</h2>
        <p class="phu">
          Đề xuất, xem Hội đồng, xếp lịch và mở phiên bảo vệ nằm trong từng đợt – chọn đợt để vào.
        </p>
        <nz-spin [nzSpinning]="dangTaiDot()">
          <div class="cuon">
            <table class="bang">
              <thead>
                <tr>
                  <th>Mã đợt</th>
                  <th>Tên đợt</th>
                  <th>Năm học · HK</th>
                  <th>Trạng thái</th>
                  <th>Vào</th>
                </tr>
              </thead>
              <tbody>
                @for (d of dsDot(); track d.id) {
                  <tr>
                    <td class="ma">{{ d.maDot }}</td>
                    <td>{{ d.tenDot }}</td>
                    <td>{{ d.namHoc }} · HK{{ d.hocKy }}</td>
                    <td>
                      <nz-tag [nzColor]="nhanDot(d.trangThai).color">{{
                        nhanDot(d.trangThai).label
                      }}</nz-tag>
                    </td>
                    <td class="thao-tac">
                      <a nz-button nzSize="small" [routerLink]="['/dot-datn', d.id, 'hoi-dong']"
                        >Hội đồng</a
                      >
                      <a
                        *coQuyen="quanLyLich"
                        nz-button
                        nzSize="small"
                        [routerLink]="['/dot-datn', d.id, 'xep-lich']"
                        >Xếp lịch</a
                      >
                      <a
                        *coQuyen="quanLyLich"
                        nz-button
                        nzSize="small"
                        [routerLink]="['/dot-datn', d.id, 'phien-bao-ve']"
                        >Phiên bảo vệ</a
                      >
                    </td>
                  </tr>
                } @empty {
                  @if (!dangTaiDot()) {
                    <tr>
                      <td colspan="5" class="trong">Chưa có đợt nào trong phạm vi của bạn.</td>
                    </tr>
                  }
                }
              </tbody>
            </table>
          </div>
        </nz-spin>
      </section>
    }

    @if (coThanhVien()) {
      <section
        class="khoi"
        aria-labelledby="tieu-de-cua-toi"
        [hidden]="coQuanLy() && tabDangXem() !== 'cua-toi'"
      >
        <h2 id="tieu-de-cua-toi">Hội đồng tôi tham gia</h2>
        <nz-spin [nzSpinning]="dangTai()">
          @for (h of dsHoiDong(); track h.hoiDong.id) {
            @let tt = nhanHd(h.hoiDong.trangThai);
            <article class="the" [attr.aria-label]="'Hội đồng ' + h.hoiDong.maHD">
              <header class="the-dau">
                <div>
                  <h3>{{ h.hoiDong.maHD }} – {{ h.hoiDong.tenHD }}</h3>
                  <p class="phu">
                    {{ h.tenDot }}
                    @if (h.hoiDong.soQuyetDinh) {
                      · QĐ {{ h.hoiDong.soQuyetDinh }}
                    }
                    @if (h.hoiDong.hinhThuc === 'TrucTuyen') {
                      · Trực tuyến
                      @if (h.hoiDong.linkGhiHinh) {
                        (<a [href]="h.hoiDong.linkGhiHinh" target="_blank" rel="noopener"
                          >link ghi hình</a
                        >)
                      }
                    }
                  </p>
                </div>
                <div class="the-tag">
                  <nz-tag [nzColor]="tt.color">{{ tt.label }}</nz-tag>
                  <nz-tag nzColor="orange">Tôi: {{ tenChucDanh(h.chucDanhCuaToi) }}</nz-tag>
                  @if (dangChamDiem(h) && !h.coMatCuaToi) {
                    <nz-tag nzColor="red">Vắng mặt</nz-tag>
                  }
                </div>
              </header>
              <p class="goi-y">{{ tt.goiY }}</p>
              <p class="thanh-vien">
                @for (tv of thanhVienHieuLuc(h); track tv.id; let cuoi = $last) {
                  <span [class.toi]="tv.id === h.thanhVienIdCuaToi"
                    >{{ tenChucDanh(tv.chucDanh) }}: {{ tv.hoTen }}</span
                  >{{ cuoi ? '' : ' · ' }}
                }
              </p>
              <div class="nut-the">
                <button
                  *coQuyen="quyenPdfLich"
                  nz-button
                  nzSize="small"
                  (click)="taiLichPdf(h.hoiDong.id)"
                >
                  <app-svg-icon name="tai-xuong" /> Lịch Hội đồng (PDF)
                </button>
              </div>

              <div class="cuon">
                <table class="bang">
                  <thead>
                    <tr>
                      <th>Ngày</th>
                      <th>Ca</th>
                      <th>Phòng</th>
                      <th>MSSV</th>
                      <th>Họ tên</th>
                      <th>Trạng thái</th>
                      <th>Phiếu đã nộp</th>
                      <th>Phiếu của tôi</th>
                      <th>Thao tác</th>
                    </tr>
                  </thead>
                  <tbody>
                    @for (l of lichCua(h.hoiDong.id); track l.id) {
                      <tr>
                        <td>{{ l.ngayBaoVe | date: 'dd/MM/yyyy' }}</td>
                        <td>{{ l.ca }}</td>
                        <td>{{ l.tenPhong }}</td>
                        <td class="ma">{{ l.maSV }}</td>
                        <td>{{ l.hoTen }}</td>
                        <td>{{ tenTrangThaiLich(l.trangThai) }}</td>
                        <td>
                          @if (tinhTrang()[l.id]; as t) {
                            {{ t.soDaNop }} / {{ t.soThanhVienCoMat }}
                          } @else {
                            –
                          }
                        </td>
                        <td>
                          @if (!dangChamDiem(h)) {
                            –
                          } @else if (!h.coMatCuaToi) {
                            <span class="phu">Không chấm (vắng)</span>
                          } @else {
                            @let p = phieuCuaToi()[l.id];
                            @if (!p) {
                              <nz-tag>Chưa chấm</nz-tag>
                            } @else if (p.daNop) {
                              <nz-tag nzColor="green"
                                >Đã nộp · {{ p.diem | number: '1.1-1' : 'vi' }}</nz-tag
                              >
                            } @else {
                              <nz-tag nzColor="orange"
                                >Nháp · {{ p.diem | number: '1.1-1' : 'vi' }}</nz-tag
                              >
                            }
                          }
                        </td>
                        <td class="thao-tac">
                          @if (h.hoiDong.trangThai === 'DaMoPhien' && h.coMatCuaToi) {
                            <button
                              nz-button
                              nzType="link"
                              nzSize="small"
                              (click)="thaoTac().moPhieu(l)"
                            >
                              {{ phieuCuaToi()[l.id]?.daNop ? 'Xem phiếu' : 'Chấm phiếu' }}
                            </button>
                          }
                          @if (
                            h.hoiDong.trangThai === 'DaMoPhien' && h.chucDanhCuaToi === 'ThuKy'
                          ) {
                            <button
                              nz-button
                              nzType="link"
                              nzSize="small"
                              (click)="thaoTac().moNhapHo(l, thanhVienCoMat(h))"
                            >
                              Nhập hộ
                            </button>
                          }
                          @if (dangChamDiem(h)) {
                            <button
                              nz-button
                              nzType="link"
                              nzSize="small"
                              (click)="
                                thaoTac().moBienBan(l, {
                                  lap: h.chucDanhCuaToi === 'ThuKy',
                                  xacNhan: h.chucDanhCuaToi === 'ChuTich',
                                })
                              "
                            >
                              Biên bản
                            </button>
                          }
                        </td>
                      </tr>
                    } @empty {
                      <tr>
                        <td colspan="9" class="trong">Hội đồng chưa được xếp buổi bảo vệ nào.</td>
                      </tr>
                    }
                  </tbody>
                </table>
              </div>
            </article>
          } @empty {
            @if (!dangTai()) {
              <p class="trong">Bạn chưa là thành viên Hội đồng nào đang còn hiệu lực.</p>
            }
          }
        </nz-spin>
      </section>
    }

    <app-phieu-bien-ban-drawers (daThayDoi)="taiTinhTrangBuoi($event)" />
  `,
  styles: `
    .khoi {
      margin-bottom: 24px;
    }
    h2 {
      font-size: 18px;
      margin-bottom: 4px;
    }
    .phu,
    .trong {
      color: var(--upm-muted);
    }
    .cuon {
      overflow-x: auto;
    }
    .bang {
      width: 100%;
      border-collapse: collapse;
      margin: 8px 0;
      background: var(--upm-surface);
    }
    .bang th,
    .bang td {
      border: 1px solid var(--upm-border);
      padding: 6px 8px;
      text-align: left;
      vertical-align: middle;
    }
    .ma {
      font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
      white-space: nowrap;
    }
    .thao-tac {
      white-space: nowrap;
    }
    .thao-tac a + a {
      margin-left: 6px;
    }
    .the {
      padding: 16px;
      margin-bottom: 16px;
      border: 1px solid var(--upm-border);
      border-radius: 12px;
      background: var(--upm-surface);
      box-shadow: var(--upm-shadow);
    }
    .the-dau {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 8px;
    }
    .the-dau h3 {
      margin: 0;
      font-size: 16px;
    }
    .the-dau .phu {
      margin: 2px 0 0;
    }
    .the-tag {
      display: flex;
      flex-wrap: wrap;
      align-items: flex-start;
      gap: 4px 0;
    }
    .goi-y {
      margin: 8px 0 4px;
      padding: 6px 10px;
      border-left: 3px solid var(--upm-sky-strong);
      background: var(--upm-sky-wash);
      border-radius: 4px;
    }
    .thanh-vien {
      margin: 4px 0 8px;
    }
    .toi {
      font-weight: 600;
      color: var(--upm-sunset-strong);
    }
    .nut-the:empty {
      display: none;
    }
  `,
})
export class HoiDongCuaToiPage {
  private readonly hdApi = inject(HoiDongService);
  private readonly lichApi = inject(LichBaoVeService);
  private readonly chamApi = inject(ChamDiemService);
  private readonly dotApi = inject(DotDatnService);
  private readonly tepApi = inject(HoiDongTepService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly thaoTac = viewChild.required(PhieuBienBanDrawers);
  protected readonly quanLyLich = QUAN_LY_LICH;
  protected readonly quyenPdfLich = [Quyen.LichBaoVeXep, Quyen.DotQuanLy, Quyen.HoiDongDeXuat];
  protected readonly nhanHd = nhanTrangThaiHoiDong;
  protected readonly nhanDot = nhanTrangThaiDot;

  protected readonly dsHoiDong = signal<HoiDongCuaToiItem[]>([]);
  protected readonly lich = signal<LichBaoVeItem[]>([]);
  protected readonly tinhTrang = signal<Record<number, TinhTrangPhieuItem>>({});
  protected readonly phieuCuaToi = signal<Record<number, PhieuDiemItem | null>>({});
  protected readonly dsDot = signal<DotDatnItem[]>([]);
  protected readonly dangTai = signal(true);
  protected readonly dangTaiDot = signal(false);
  protected readonly loi = signal<string | null>(null);

  protected readonly coQuanLy = computed(() => this.auth.coQuyen(...QUAN_LY_HOI_DONG));
  /** Giảng viên luôn thấy khu này (kể cả khi chưa thuộc Hội đồng nào); vai trò khác chỉ khi thật sự là thành viên. */
  protected readonly coThanhVien = computed(
    () => this.auth.coVaiTro('GiangVien') || this.dsHoiDong().length > 0,
  );
  protected readonly tabCon = signal<'cua-toi' | 'quan-ly' | null>(null);
  protected readonly tabDangXem = computed<'cua-toi' | 'quan-ly'>(() => {
    const chon = this.tabCon();
    if (chon) return chon;
    if (this.dsHoiDong().length > 0) return 'cua-toi';
    if (this.coQuanLy()) return 'quan-ly';
    return 'cua-toi';
  });

  constructor() {
    this.taiHoiDong();
    if (this.coQuanLy()) this.taiDot();
  }

  protected tenChucDanh(ma: string): string {
    return TEN_CHUC_DANH[ma] ?? ma;
  }

  protected tenTrangThaiLich(ma: string): string {
    return TEN_TRANG_THAI_LICH[ma] ?? ma;
  }

  /** Đang hoặc đã chấm điểm: có phiếu, biên bản để xem. */
  protected dangChamDiem(h: HoiDongCuaToiItem): boolean {
    return h.hoiDong.trangThai === 'DaMoPhien' || h.hoiDong.trangThai === 'DaChot';
  }

  protected thanhVienHieuLuc(h: HoiDongCuaToiItem): ThanhVienHoiDongItem[] {
    return h.hoiDong.thanhViens.filter((t) => t.dangHieuLuc);
  }

  protected thanhVienCoMat(h: HoiDongCuaToiItem): ThanhVienHoiDongItem[] {
    return h.hoiDong.thanhViens.filter((t) => t.dangHieuLuc && t.coMat);
  }

  protected lichCua(hoiDongId: number): LichBaoVeItem[] {
    return this.lich().filter((l) => l.hoiDongId === hoiDongId);
  }

  protected taiLichPdf(hoiDongId: number): void {
    this.loi.set(null);
    this.tepApi
      .taiLichHoiDongPdf(hoiDongId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: () => this.loi.set('Không tải được lịch Hội đồng (PDF). Thử lại sau.'),
      });
  }

  /** Sau khi ghi phiếu / nhập hộ / biên bản: cập nhật tình trạng phiếu và phiếu của tôi của buổi đó. */
  protected taiTinhTrangBuoi(lichId: number): void {
    const l = this.lich().find((x) => x.id === lichId);
    const h = l && this.dsHoiDong().find((x) => x.hoiDong.id === l.hoiDongId);
    if (l && h) this.taiPhieu(h, [l]);
  }

  private taiHoiDong(): void {
    this.dangTai.set(true);
    forkJoin({
      ds: this.hdApi.hoiDongCuaToi(),
      lich: this.lichApi.lichBaoVeCuaToi().pipe(catchError(() => of([] as LichBaoVeItem[]))),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ ds, lich }) => {
          this.dsHoiDong.set(ds);
          this.lich.set(lich);
          this.dangTai.set(false);
          for (const h of ds) {
            if (this.dangChamDiem(h)) this.taiPhieu(h, this.lichCua(h.hoiDong.id));
          }
        },
        error: () => {
          this.dangTai.set(false);
          this.loi.set('Không tải được danh sách Hội đồng. Thử lại sau.');
        },
      });
  }

  /** Tình trạng phiếu (không lộ điểm người khác) và phiếu của chính mình nếu có mặt. */
  private taiPhieu(h: HoiDongCuaToiItem, lichs: LichBaoVeItem[]): void {
    for (const l of lichs) {
      this.chamApi
        .phieuTinhTrang({ id: l.id })
        .pipe(
          catchError(() => of(null)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((t) => {
          if (t) this.tinhTrang.update((m) => ({ ...m, [l.id]: t }));
        });
      if (!h.coMatCuaToi) continue;
      this.chamApi
        .phieuCuaToi({ id: l.id })
        .pipe(
          catchError(() => of(null)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((p) => this.phieuCuaToi.update((m) => ({ ...m, [l.id]: p })));
    }
  }

  private taiDot(): void {
    this.dangTaiDot.set(true);
    this.dotApi
      .dotDatnDanhSach({ page: 1, pageSize: 50 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => {
          this.dsDot.set(kq.items);
          this.dangTaiDot.set(false);
        },
        error: () => {
          this.dangTaiDot.set(false);
          this.loi.set('Không tải được danh sách đợt. Thử lại sau.');
        },
      });
  }
}
