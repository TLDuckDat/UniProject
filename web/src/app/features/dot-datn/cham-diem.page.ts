import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  input,
  numberAttribute,
  signal,
  viewChild,
} from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, of } from 'rxjs';

import type { ChotDiemKetQua } from '../../api/models/chot-diem-ket-qua';
import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import type { TinhTrangPhieuItem } from '../../api/models/tinh-trang-phieu-item';
import { ChamDiemService } from '../../api/services/cham-diem.service';
import { ChotDiemService } from '../../api/services/chot-diem.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { SuaDiemService } from '../../api/services/sua-diem.service';
import { Quyen } from '../../core/auth/quyen';
import { PhieuBienBanDrawers } from '../../shared/components/phieu-bien-ban/phieu-bien-ban.drawers';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';
import { BangDiemExcelService, luuTepVeMay } from './bang-diem-excel.service';
import { thongBaoLoi } from './hoi-dong.page';

const TEN_TRANG_THAI_HD: Record<string, string> = {
  Nhap: 'Nháp',
  DaDuyet: 'Đã có QĐ',
  DaMoPhien: 'Đang mở phiên',
  DaChot: 'Đã chốt',
};

const TEN_TRANG_THAI_LICH: Record<string, string> = {
  DuKien: 'Dự kiến',
  DaBaoVe: 'Đã bảo vệ',
  VangCoLyDo: 'Vắng có lý do',
  VangKhongLyDo: 'Vắng không lý do',
  BaoVeBu: 'Bảo vệ bù',
};

/**
 * Chấm điểm bảo vệ (Phần 12.8): thành viên có mặt nhập và nộp phiếu; Thư ký nhập hộ (E11) và lập biên bản;
 * Chủ tịch xác nhận chênh lệch (E10); PĐT chốt điểm và sửa điểm sau chốt (F06). Mọi kiểm tra là của server.
 */
@Component({
  selector: 'app-cham-diem-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzDrawerModule,
    NzInputNumberModule,
    NzSelectModule,
    NzTagModule,
    CoQuyenDirective,
    HuongDanNoteComponent,
    PhieuBienBanDrawers,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Chấm điểm bảo vệ</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Chấm điểm bảo vệ</h1>
    <app-huong-dan-note muc="cham-diem" />
    <div class="xuat">
      <button *coQuyen="quyen.DotQuanLy" nz-button (click)="xuatExcel()">Xuất bảng điểm đợt</button>
    </div>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    <div class="chon">
      <nz-select
        [ngModel]="hdChon()?.id ?? null"
        (ngModelChange)="chonHd($event)"
        nzPlaceHolder="Chọn Hội đồng"
        style="min-width: 320px"
      >
        @for (h of dsHd(); track h.id) {
          <nz-option
            [nzValue]="h.id"
            [nzLabel]="h.maHD + ' – ' + h.tenHD + ' · ' + tenTrangThaiHd(h.trangThai)"
          />
        }
      </nz-select>
      @if (hdChon(); as hd) {
        @if (hd.trangThai === 'DaMoPhien') {
          <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="chotHd()">
            Chốt điểm Hội đồng
          </button>
        }
      }
    </div>

    @if (ketQuaChot(); as kq) {
      <nz-alert
        nzType="success"
        nzShowIcon
        [nzMessage]="'Đã chốt ' + kq.sinhVien.length + ' sinh viên.'"
      />
      <table class="bang">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Điểm quá trình</th>
            <th>Điểm bảo vệ</th>
            <th>Điểm ĐATN</th>
            <th>Chữ</th>
            <th>Hệ 4</th>
            <th>Kết quả</th>
          </tr>
        </thead>
        <tbody>
          @for (s of kq.sinhVien; track s.svTrongDotId) {
            <tr>
              <td>{{ s.maSV }}</td>
              <td>{{ s.diemQuaTrinh | number: '1.1-1' : 'vi' }}</td>
              <td>{{ s.diemBaoVe | number: '1.1-1' : 'vi' }}</td>
              <td>{{ s.diemDATN | number: '1.1-1' : 'vi' }}</td>
              <td>{{ s.diemChu }}</td>
              <td>{{ s.diemHe4 | number: '1.2-2' : 'vi' }}</td>
              <td>
                <nz-tag [nzColor]="s.dat ? 'green' : 'red'">{{
                  s.dat ? 'Đạt' : 'Không đạt'
                }}</nz-tag>
                <button
                  nz-button
                  nzType="link"
                  nzSize="small"
                  (click)="moSua(s.svTrongDotId, s.maSV)"
                >
                  Sửa điểm
                </button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    }

    @if (hdChon(); as hd) {
      <h3>Buổi bảo vệ của {{ hd.maHD }}</h3>
      <table class="bang">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Họ tên</th>
            <th>Ngày</th>
            <th>Ca</th>
            <th>Phòng</th>
            <th>Trạng thái</th>
            <th>Phiếu đã nộp</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          @for (l of lichHd(); track l.id) {
            <tr>
              <td>{{ l.maSV }}</td>
              <td>{{ l.hoTen }}</td>
              <td>{{ l.ngayBaoVe | date: 'dd/MM/yyyy' }}</td>
              <td>{{ l.ca }}</td>
              <td>{{ l.tenPhong }}</td>
              <td>{{ tenTrangThaiLich(l.trangThai) }}</td>
              <td>
                {{ tinhTrang()[l.id]?.soDaNop ?? '–' }} /
                {{ tinhTrang()[l.id]?.soThanhVienCoMat ?? '–' }}
              </td>
              <td class="thao-tac">
                @if (hd.trangThai === 'DaMoPhien') {
                  <button nz-button nzType="link" nzSize="small" (click)="thaoTac().moPhieu(l)">
                    Phiếu của tôi
                  </button>
                  <button
                    nz-button
                    nzType="link"
                    nzSize="small"
                    (click)="thaoTac().moNhapHo(l, thanhVienCoMat())"
                  >
                    Nhập hộ
                  </button>
                }
                <button nz-button nzType="link" nzSize="small" (click)="thaoTac().moBienBan(l)">
                  Biên bản
                </button>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="8" class="trong">Hội đồng này chưa có buổi bảo vệ.</td>
            </tr>
          }
        </tbody>
      </table>
    }

    <app-phieu-bien-ban-drawers (daThayDoi)="sauKhiGhi($event)" />

    <nz-drawer
      [nzVisible]="drawerSua()"
      nzTitle="Sửa điểm sau chốt"
      [nzWidth]="440"
      (nzOnClose)="drawerSua.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Bắt buộc ngày ký và lý do (số quyết định tự tăng nếu để trống). Không được làm đổi
          đạt/không đạt.
        </p>
        <form [formGroup]="formSua" class="cot">
          <label
            >Số quyết định
            <input
              formControlName="soQuyetDinh"
              placeholder="Tự động tăng nếu để trống (VD: QD001)"
          /></label>
          <label>Ngày ký <input type="date" formControlName="ngayKy" /></label>
          <label>Lý do sửa <textarea rows="3" formControlName="lyDo"></textarea></label>
          <label
            >Điểm bảo vệ mới · để trống nếu không đổi
            <nz-input-number
              formControlName="diemBaoVe"
              [nzMin]="0"
              [nzMax]="10"
              [nzPrecision]="1"
              [nzStep]="0.1"
          /></label>
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuSua()">
          Lưu sửa điểm
        </button>
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .chon {
        display: flex;
        gap: 8px;
        align-items: center;
        flex-wrap: wrap;
        margin: 12px 0;
      }
      .bang {
        width: 100%;
        border-collapse: collapse;
        margin: 12px 0;
      }
      .bang th,
      .bang td {
        border: 1px solid #e5e5e5;
        padding: 6px 8px;
        text-align: left;
      }
      .thao-tac {
        white-space: nowrap;
      }
      .trong,
      .hint {
        color: rgba(0, 0, 0, 0.45);
      }
      .e09 {
        display: flex;
        align-items: center;
        gap: 8px;
      }
      .xuat {
        display: flex;
        justify-content: flex-end;
        margin-bottom: 8px;
      }
      /* Máy tính bảng và màn hình hẹp: thanh chọn Hội đồng xuống dòng, các ô chiếm đủ chiều rộng. */
      @media (max-width: 1024px) {
        .chon {
          flex-wrap: wrap;
        }
        .chon nz-select {
          min-width: 100% !important;
          width: 100%;
        }
      }
      @media (max-width: 600px) {
        .xuat {
          justify-content: stretch;
        }
        .xuat button {
          width: 100%;
        }
      }
      .cot {
        display: grid;
        gap: 12px;
        margin-bottom: 16px;
      }
      textarea {
        width: 100%;
      }
    `,
  ],
})
export class ChamDiemPage implements OnInit {
  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  private readonly hdApi = inject(HoiDongService);
  private readonly lichApi = inject(LichBaoVeService);
  private readonly chamApi = inject(ChamDiemService);
  private readonly chotApi = inject(ChotDiemService);
  private readonly suaApi = inject(SuaDiemService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  readonly dsHd = signal<HoiDongItem[]>([]);
  readonly hdChon = signal<HoiDongItem | null>(null);
  readonly lichDot = signal<LichBaoVeItem[]>([]);
  readonly tinhTrang = signal<Record<number, TinhTrangPhieuItem>>({});
  /** Phiếu của tôi, nhập hộ, biên bản: component dùng chung với trang «Hội đồng & bảo vệ». */
  protected readonly thaoTac = viewChild.required(PhieuBienBanDrawers);
  readonly ketQuaChot = signal<ChotDiemKetQua | null>(null);
  readonly svSua = signal<{ id: number; maSV: string } | null>(null);
  readonly loi = signal<string | null>(null);
  protected readonly quyen = Quyen;
  private readonly excelApi = inject(BangDiemExcelService);

  /** Tải bảng điểm đợt (.xlsx) của đợt đang mở. Server kiểm phạm vi; lỗi nghiệp vụ hiển thị nguyên văn. */
  xuatExcel(): void {
    this.loi.set(null);
    this.excelApi
      .taiBangDiemDot(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }
  readonly dangLuu = signal(false);
  readonly drawerSua = signal(false);

  readonly lichHd = computed(() => {
    const hd = this.hdChon();
    return hd ? this.lichDot().filter((l) => l.hoiDongId === hd.id) : [];
  });
  readonly thanhVienCoMat = computed(() =>
    (this.hdChon()?.thanhViens ?? []).filter((t) => t.dangHieuLuc && t.coMat),
  );

  readonly formSua = new FormGroup({
    soQuyetDinh: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(50)] }),
    ngayKy: new FormControl(new Date().toISOString().slice(0, 10), {
      nonNullable: true,
      validators: [Validators.required],
    }),
    lyDo: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    diemBaoVe: new FormControl<number | null>(null),
  });

  ngOnInit(): void {
    this.hdApi
      .hoiDongDanhSach({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.dsHd.set(ds));
  }

  tenTrangThaiHd(ma: string): string {
    return TEN_TRANG_THAI_HD[ma] ?? ma;
  }

  tenTrangThaiLich(ma: string): string {
    return TEN_TRANG_THAI_LICH[ma] ?? ma;
  }

  chonHd(hdId: number | null): void {
    const hd = this.dsHd().find((h) => h.id === hdId) ?? null;
    this.hdChon.set(hd);
    this.ketQuaChot.set(null);
    this.loi.set(null);
    if (hd) this.taiLich();
  }

  private taiLich(): void {
    this.lichApi
      .lichBaoVeDanhSach({ dotId: this.id() })
      .pipe(
        catchError(() => of([] as LichBaoVeItem[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((ds) => {
        this.lichDot.set(ds);
        this.taiTinhTrang(ds.filter((l) => l.hoiDongId === this.hdChon()?.id));
      });
  }

  private taiTinhTrang(lichs: LichBaoVeItem[]): void {
    for (const l of lichs) {
      this.chamApi
        .phieuTinhTrang({ id: l.id })
        .pipe(
          catchError(() => of(null)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((tt) => {
          if (tt) this.tinhTrang.update((m) => ({ ...m, [l.id]: tt }));
        });
    }
  }

  /** Đã ghi phiếu / nhập hộ / biên bản trên một buổi: cập nhật số phiếu đã nộp của buổi đó. */
  sauKhiGhi(lichId: number): void {
    const l = this.lichHd().find((x) => x.id === lichId);
    if (l) this.taiTinhTrang([l]);
  }

  chotHd(): void {
    const hd = this.hdChon();
    if (!hd) return;
    this.dangLuu.set(true);
    this.loi.set(null);
    this.chotApi
      .hoiDongChotDiem({ id: hd.id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => {
          this.dangLuu.set(false);
          this.ketQuaChot.set(kq);
          this.message.success('Đã chốt điểm Hội đồng.');
          this.hdApi
            .hoiDongDanhSach({ dotId: this.id() })
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe((ds) => {
              this.dsHd.set(ds);
              this.hdChon.set(ds.find((h) => h.id === hd.id) ?? null);
            });
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  moSua(svTrongDotId: number, maSV: string): void {
    this.svSua.set({ id: svTrongDotId, maSV });
    this.formSua.reset({
      soQuyetDinh: '',
      ngayKy: new Date().toISOString().slice(0, 10),
      lyDo: '',
      diemBaoVe: null,
    });
    this.loi.set(null);
    this.drawerSua.set(true);
  }

  luuSua(): void {
    const sv = this.svSua();
    if (!sv || this.formSua.invalid) {
      this.loi.set('Nhập ngày ký và lý do.');
      return;
    }
    const v = this.formSua.getRawValue();
    this.dangLuu.set(true);
    this.suaApi
      .diemSuaSauChot({
        dotId: this.id(),
        svTrongDotId: sv.id,
        body: {
          soQuyetDinh: v.soQuyetDinh.trim(),
          ngayKy: v.ngayKy,
          lyDo: v.lyDo.trim(),
          diemBaoVe: v.diemBaoVe,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerSua.set(false);
          this.loi.set(null);
          this.message.success(`Đã sửa điểm sinh viên ${sv.maSV} (QĐ sửa điểm).`);
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }
}
