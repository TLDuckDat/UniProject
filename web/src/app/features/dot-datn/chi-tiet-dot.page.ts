import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  numberAttribute,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDescriptionsModule } from 'ng-zorro-antd/descriptions';
import { NzDropDownModule } from 'ng-zorro-antd/dropdown';
import { NzMenuModule } from 'ng-zorro-antd/menu';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzPopconfirmModule } from 'ng-zorro-antd/popconfirm';
import { NzTabsModule } from 'ng-zorro-antd/tabs';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { DotDatnItem } from '../../api/models/dot-datn-item';
import type { HoSoXetGiaoItem } from '../../api/models/ho-so-xet-giao-item';
import type { KhieuNaiItem } from '../../api/models/khieu-nai-item';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { Quyen } from '../../core/auth/quyen';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { BangDiemExcelService, luuTepVeMay } from './bang-diem-excel.service';
import { BaoCaoExcelService, LoaiBaoCao, NHAN_BAO_CAO } from './bao-cao-excel.service';
import { nhanTrangThaiDot } from './dot-datn-nhan';
import { thongBaoLoi } from './hoi-dong.page';
import { KetQuaXetGiaoDrawer } from './ket-qua-xet-giao.drawer';
import { TabKhieuNaiComponent } from './tab-khieu-nai.component';
import { TabQuyetDinhComponent } from './tab-quyet-dinh.component';
import { TabSinhVienComponent } from './tab-sinh-vien.component';
import { XetTotNghiepExcelService } from './xet-tot-nghiep-excel.service';

/**
 * Chi tiết đợt:
 * - Tổ chức lại 10 nút rời rạc thành Sơ đồ Quy trình Đợt 5 giai đoạn theo đúng trình tự thời gian.
 * - Gom 6 nút tải Excel vào menu thả xuống «Xuất báo cáo (.xlsx) ▾» trên thanh đầu trang để nhường không gian cho bảng thao tác.
 */
@Component({
  selector: 'app-chi-tiet-dot-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    RouterLink,
    CoQuyenDirective,
    NzBreadCrumbModule,
    NzButtonModule,
    NzDescriptionsModule,
    NzDropDownModule,
    NzMenuModule,
    NzPopconfirmModule,
    NzTabsModule,
    NzTagModule,
    KetQuaXetGiaoDrawer,
    SvgIconComponent,
    TabKhieuNaiComponent,
    TabQuyetDinhComponent,
    TabSinhVienComponent,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item>{{ dot()?.maDot ?? '…' }}</nz-breadcrumb-item>
    </nz-breadcrumb>

    @if (dot(); as d) {
      <section class="page-head">
        <div>
          <h2>
            {{ d.tenDot }}
            <nz-tag [nzColor]="trangThai(d.trangThai).color">{{
              trangThai(d.trangThai).label
            }}</nz-tag>
          </h2>
          <p>
            Mã đợt: <strong>{{ d.maDot }}</strong> · {{ d.namHoc }} – HK{{ d.hocKy }} · Bắt đầu
            {{ d.ngayBatDau | date: 'dd/MM/yyyy' }} ({{ d.soTuan }} tuần) · Hạn nộp quyển
            {{ d.ngayNopQuyenHan | date: 'dd/MM/yyyy' }} · <strong>{{ d.soHoSo }}</strong> hồ sơ
          </p>
        </div>

        <div class="cum-nut-dau">
          <button
            *coQuyen="quyen.DotQuanLy"
            nz-button
            nz-dropdown
            [nzDropdownMenu]="menuBaoCao"
            nzPlacement="bottomRight"
          >
            <app-svg-icon name="tai-xuong" />
            <span>Xuất báo cáo (.xlsx)</span>
            <app-svg-icon name="mui-ten-xuong" />
          </button>
          <nz-dropdown-menu #menuBaoCao="nzDropdownMenu">
            <ul nz-menu>
              @for (b of baoCao; track b) {
                <li nz-menu-item tabindex="0" (click)="taiBaoCao(b)" (keydown.enter)="taiBaoCao(b)">
                  Báo cáo {{ nhanBaoCao[b] }}
                </li>
              }
              <li nz-menu-divider></li>
              <li nz-menu-item tabindex="0" (click)="taiBangDiem()" (keydown.enter)="taiBangDiem()">
                Bảng điểm toàn đợt
              </li>
              <li
                nz-menu-item
                tabindex="0"
                (click)="taiDsXetTotNghiep()"
                (keydown.enter)="taiDsXetTotNghiep()"
              >
                Danh sách đủ điều kiện xét tốt nghiệp
              </li>
            </ul>
          </nz-dropdown-menu>

          <a
            *coQuyen="quyen.DotQuanLy"
            nz-button
            nzType="primary"
            nzGhost
            [routerLink]="['/dot-datn', d.id, 'thong-ke']"
          >
            Thống kê &amp; Biểu đồ
          </a>

          @if (d.trangThai !== 'Dong') {
            <button
              nz-button
              nzDanger
              *coQuyen="quyen.DotQuanLy"
              nz-popconfirm
              nzPopconfirmTitle="Đóng đợt? Sau khi đóng không thêm sinh viên, không chạy xét."
              (nzOnConfirm)="dongDot()"
            >
              Đóng đợt
            </button>
          }
        </div>
      </section>

      <!-- Bản đồ quy trình Đợt ĐATN theo 5 giai đoạn nghiệp vụ rõ ràng -->
      <nav class="quy-trinh-dot" aria-label="Các giai đoạn điều phối đợt ĐATN">
        <div class="buoc-dot buoc-dot--dang-xem" *coQuyen="quyen.DotQuanLy">
          <div class="buoc-dot-dau">
            <span class="buoc-so">1</span>
            <strong>Xét giao &amp; Quyết định</strong>
          </div>
          <span class="buoc-phu">Đang mở bên dưới (Thêm SV, Chạy xét, QĐ giao)</span>
        </div>

        <div class="buoc-dot" *coQuyen="quyen.DotQuanLy">
          <div class="buoc-dot-dau">
            <span class="buoc-so">2</span>
            <strong>Xét điều kiện bảo vệ</strong>
          </div>
          <div class="buoc-nut">
            <a nz-button nzSize="small" [routerLink]="['/dot-datn', d.id, 'xet-bao-ve']">
              Xét điều kiện bảo vệ
            </a>
          </div>
        </div>

        <div class="buoc-dot">
          <div class="buoc-dot-dau">
            <span class="buoc-so">3</span>
            <strong>Hội đồng &amp; Xếp lịch</strong>
          </div>
          <div class="buoc-nut">
            <a nz-button nzSize="small" [routerLink]="['/dot-datn', d.id, 'hoi-dong']">
              Hội đồng bảo vệ
            </a>
            <a
              *coQuyen="[quyen.DanhMucQuanLy, quyen.LichBaoVeQuanLy]"
              nz-button
              nzSize="small"
              [routerLink]="['/dot-datn', d.id, 'phong']"
            >
              Phòng bảo vệ
            </a>
            <a
              *coQuyen="[quyen.DotQuanLy, quyen.LichBaoVeQuanLy]"
              nz-button
              nzSize="small"
              [routerLink]="['/dot-datn', d.id, 'xep-lich']"
            >
              Xếp lịch bảo vệ
            </a>
          </div>
        </div>

        <div class="buoc-dot" *coQuyen="[quyen.DotQuanLy, quyen.LichBaoVeQuanLy]">
          <div class="buoc-dot-dau">
            <span class="buoc-so">4</span>
            <strong>Phiên bảo vệ &amp; Chấm điểm</strong>
          </div>
          <div class="buoc-nut">
            <a nz-button nzSize="small" [routerLink]="['/dot-datn', d.id, 'phien-bao-ve']">
              Phiên bảo vệ
            </a>
            <a
              *coQuyen="quyen.DotQuanLy"
              nz-button
              nzSize="small"
              [routerLink]="['/dot-datn', d.id, 'cham-diem']"
            >
              Chấm điểm bảo vệ
            </a>
          </div>
        </div>

        <div class="buoc-dot" *coQuyen="quyen.DotQuanLy">
          <div class="buoc-dot-dau">
            <span class="buoc-so">5</span>
            <strong>Tổng kết &amp; Làm lại</strong>
          </div>
          <div class="buoc-nut">
            <a nz-button nzSize="small" [routerLink]="['/dot-datn', d.id, 'xet-tot-nghiep']">
              Xét tốt nghiệp
            </a>
            <a nz-button nzSize="small" [routerLink]="['/dot-datn', d.id, 'lam-lai']">
              Hồ sơ làm lại
            </a>
          </div>
        </div>
      </nav>

      <nz-tabs class="tabs" [nzAnimated]="false">
        <nz-tab nzTitle="Sinh viên & xét giao" *coQuyen="quyen.DotQuanLy">
          <app-tab-sinh-vien [dot]="d" (daThayDoi)="taiDot()" />
        </nz-tab>
        <nz-tab nzTitle="Khiếu nại kết quả xét" *coQuyen="quyen.XetDieuKienChay">
          <app-tab-khieu-nai
            [dot]="d"
            (xemKetQua)="xemTuKhieuNai($event)"
            (daXuLy)="tabSinhVien()?.taiLai()"
          />
        </nz-tab>
        <nz-tab nzTitle="Quyết định giao" *coQuyen="quyen.DotQuanLy">
          <app-tab-quyet-dinh [dot]="d" (daGhiNhan)="tabSinhVien()?.taiLai()" />
        </nz-tab>
      </nz-tabs>

      <app-ket-qua-xet-giao-drawer [hoSo]="dangXem()" (dong)="dangXem.set(null)" />
    }
  `,
  styles: `
    nz-breadcrumb {
      margin-bottom: 10px;
    }
    h2 nz-tag {
      vertical-align: middle;
      margin-left: 8px;
    }
    .cum-nut-dau {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
    }
    .cum-nut-dau button {
      display: inline-flex;
      align-items: center;
      gap: 6px;
    }

    /* Thanh quy trình 5 giai đoạn của đợt — cân đối trên mọi độ phân giải */
    .quy-trinh-dot {
      display: grid;
      grid-template-columns: repeat(5, minmax(0, 1fr));
      gap: 12px;
      margin-bottom: 16px;
    }
    @media (max-width: 1280px) {
      .quy-trinh-dot {
        grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
      }
    }
    @media (max-width: 640px) {
      .quy-trinh-dot {
        grid-template-columns: 1fr;
      }
    }
    .buoc-dot {
      display: flex;
      flex-direction: column;
      gap: 8px;
      padding: 12px 14px;
      border-radius: 10px;
      border: 1px solid var(--upm-border);
      background: #ffffff;
    }
    .buoc-dot--dang-xem {
      border: 1.5px solid #1e293b;
      background: var(--utc2-gold, #f5d033);
    }
    .buoc-dot-dau {
      display: flex;
      align-items: center;
      gap: 8px;
      font-size: 13.5px;
    }
    .buoc-so {
      display: inline-grid;
      place-items: center;
      width: 22px;
      height: 22px;
      border-radius: 50%;
      background: #e2e8f0;
      color: #334155;
      font-size: 12px;
      font-weight: 700;
      flex: 0 0 auto;
    }
    .buoc-dot--dang-xem .buoc-so {
      background: var(--upm-primary);
      color: #fff;
    }
    .buoc-phu {
      font-size: 12px;
      color: #1e40af;
    }
    .buoc-nut {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
    }
    .tabs {
      margin-top: 8px;
    }
  `,
})
export class ChiTietDotPage {
  private readonly api = inject(DotDatnService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required({ transform: numberAttribute });

  protected readonly quyen = Quyen;
  protected readonly baoCao: LoaiBaoCao[] = [
    'xet-giao',
    'phan-cong',
    'lich-bao-ve',
    'hoan-lam-lai',
  ];
  protected readonly nhanBaoCao = NHAN_BAO_CAO;
  private readonly baoCaoApi = inject(BaoCaoExcelService);
  private readonly bangDiemApi = inject(BangDiemExcelService, { optional: true });
  private readonly xetTotNghiepApi = inject(XetTotNghiepExcelService, { optional: true });
  protected readonly trangThai = nhanTrangThaiDot;
  protected readonly dot = signal<DotDatnItem | null>(null);
  protected readonly dangXem = signal<HoSoXetGiaoItem | null>(null);
  protected readonly tabSinhVien = viewChild(TabSinhVienComponent);

  taiBaoCao(loai: LoaiBaoCao): void {
    this.baoCaoApi
      .taiBaoCao(this.id(), loai)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.message.error(thongBaoLoi(e)),
      });
  }

  taiBangDiem(): void {
    if (!this.bangDiemApi) return;
    this.bangDiemApi
      .taiBangDiemDot(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.message.error(thongBaoLoi(e)),
      });
  }

  taiDsXetTotNghiep(): void {
    if (!this.xetTotNghiepApi) return;
    this.xetTotNghiepApi
      .taiDanhSachDayXet(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.message.error(thongBaoLoi(e)),
      });
  }

  constructor() {
    effect(() => {
      this.id();
      this.taiDot();
    });
  }

  protected taiDot(): void {
    this.api
      .dotDatnLay({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((d) => this.dot.set(d));
  }

  protected dongDot(): void {
    this.api
      .dotDatnDong({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((d) => {
        this.dot.set(d);
        this.message.success('Đã đóng đợt.');
      });
  }

  protected xemTuKhieuNai(k: KhieuNaiItem): void {
    this.api
      .dotDatnHoSo({ id: this.id(), q: k.maSV, pageSize: 50 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((res) => this.dangXem.set(res.items.find((x) => x.id === k.svTrongDotId) ?? null));
  }
}
