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
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzDescriptionsModule } from 'ng-zorro-antd/descriptions';
import { NzMessageService } from 'ng-zorro-antd/message';
import { BangDiemExcelService, luuTepVeMay } from './bang-diem-excel.service';
import { BaoCaoExcelService, LoaiBaoCao, NHAN_BAO_CAO } from './bao-cao-excel.service';
import { thongBaoLoi } from './hoi-dong.page';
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
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';
import { nhanTrangThaiDot } from './dot-datn-nhan';
import { KetQuaXetGiaoDrawer } from './ket-qua-xet-giao.drawer';
import { TabKhieuNaiComponent } from './tab-khieu-nai.component';
import { TabQuyetDinhComponent } from './tab-quyet-dinh.component';
import { TabSinhVienComponent } from './tab-sinh-vien.component';
import { XetTotNghiepExcelService } from './xet-tot-nghiep-excel.service';

/**
 * Chi tiết đợt: thông tin & mốc, khu xuất báo cáo Excel tập trung, tab Sinh viên (xét giao), Khiếu nại, Quyết định giao.
 * Giáo vụ (LichBaoVe.QuanLy, không có Dot.QuanLy) chỉ thấy lối vào hội đồng, xếp lịch, phòng.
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
    NzCardModule,
    NzDescriptionsModule,
    NzPopconfirmModule,
    NzTabsModule,
    NzTagModule,
    HuongDanNoteComponent,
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
        </div>
        <a nz-button nzType="default" [routerLink]="['/dot-datn', d.id, 'hoi-dong']"
          >Hội đồng bảo vệ</a
        >
        <a
          *coQuyen="[quyen.DotQuanLy, quyen.LichBaoVeQuanLy]"
          nz-button
          nzType="default"
          [routerLink]="['/dot-datn', d.id, 'xep-lich']"
          >Xếp lịch bảo vệ</a
        >
        <a
          *coQuyen="[quyen.DotQuanLy, quyen.LichBaoVeQuanLy]"
          nz-button
          nzType="default"
          [routerLink]="['/dot-datn', d.id, 'phien-bao-ve']"
          >Phiên bảo vệ</a
        >
        <a
          *coQuyen="[quyen.DanhMucQuanLy, quyen.LichBaoVeQuanLy]"
          nz-button
          nzType="default"
          [routerLink]="['/dot-datn', d.id, 'phong']"
          >Phòng bảo vệ</a
        >
        <a
          *coQuyen="quyen.DotQuanLy"
          nz-button
          nzType="default"
          [routerLink]="['/dot-datn', d.id, 'xet-bao-ve']"
          >Xét điều kiện bảo vệ</a
        >
        <a
          *coQuyen="quyen.DotQuanLy"
          nz-button
          nzType="default"
          [routerLink]="['/dot-datn', d.id, 'cham-diem']"
          >Chấm điểm bảo vệ</a
        >
        <a
          *coQuyen="quyen.DotQuanLy"
          nz-button
          nzType="default"
          [routerLink]="['/dot-datn', d.id, 'lam-lai']"
          >Hồ sơ làm lại</a
        >
        <a
          *coQuyen="quyen.DotQuanLy"
          nz-button
          nzType="default"
          [routerLink]="['/dot-datn', d.id, 'xet-tot-nghiep']"
          >Xét tốt nghiệp</a
        >
        <a
          *coQuyen="quyen.DotQuanLy"
          nz-button
          nzType="primary"
          [routerLink]="['/dot-datn', d.id, 'thong-ke']"
          >Thống kê & Biểu đồ</a
        >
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
      </section>

      <app-huong-dan-note muc="dot-datn-chi-tiet" />

      <nz-descriptions
        nzBordered
        nzSize="small"
        [nzColumn]="{ xxl: 4, xl: 4, lg: 3, md: 2, sm: 1, xs: 1 }"
      >
        <nz-descriptions-item nzTitle="Mã đợt">{{ d.maDot }}</nz-descriptions-item>
        <nz-descriptions-item nzTitle="Kỳ xét"
          >{{ d.namHoc }} – HK{{ d.hocKy }}</nz-descriptions-item
        >
        <nz-descriptions-item nzTitle="Bắt đầu">
          {{ d.ngayBatDau | date: 'dd/MM/yyyy' }} · {{ d.soTuan }} tuần
        </nz-descriptions-item>
        <nz-descriptions-item nzTitle="Hạn nộp quyển">{{
          d.ngayNopQuyenHan | date: 'dd/MM/yyyy'
        }}</nz-descriptions-item>
        <nz-descriptions-item nzTitle="Số hồ sơ">{{ d.soHoSo }}</nz-descriptions-item>
      </nz-descriptions>

      <nz-card
        *coQuyen="quyen.DotQuanLy"
        class="khu-bao-cao"
        nzTitle="Xuất báo cáo tổng hợp (.xlsx)"
      >
        <div class="ds-bao-cao">
          @for (b of baoCao; track b) {
            <button nz-button nzType="default" (click)="taiBaoCao(b)">
              <app-svg-icon name="tai-xuong" /> Báo cáo {{ nhanBaoCao[b] }}
            </button>
          }
          <button nz-button nzType="default" (click)="taiBangDiem()">
            <app-svg-icon name="tai-xuong" /> Bảng điểm toàn đợt
          </button>
          <button nz-button nzType="default" (click)="taiDsXetTotNghiep()">
            <app-svg-icon name="tai-xuong" /> Danh sách đủ điều kiện xét tốt nghiệp
          </button>
        </div>
      </nz-card>

      <nz-tabs class="tabs">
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
      margin-bottom: 12px;
    }
    h2 nz-tag {
      vertical-align: middle;
      margin-left: 8px;
    }
    .khu-bao-cao {
      margin-top: 16px;
    }
    .ds-bao-cao {
      display: flex;
      flex-wrap: wrap;
      gap: 10px;
    }
    .tabs {
      margin-top: 16px;
    }
  `,
})
export class ChiTietDotPage {
  private readonly api = inject(DotDatnService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  /** :id của route (withComponentInputBinding). */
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

  /** Tải một báo cáo Excel theo đợt. Lỗi nghiệp vụ hiển thị nguyên văn. */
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
