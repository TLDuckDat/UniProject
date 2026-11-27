import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzSwitchModule } from 'ng-zorro-antd/switch';
import { catchError, of } from 'rxjs';

import type { BienBanItem } from '../../../api/models/bien-ban-item';
import type { PhieuDiemItem } from '../../../api/models/phieu-diem-item';
import type { ThanhVienHoiDongItem } from '../../../api/models/thanh-vien-hoi-dong-item';
import { BienBanService } from '../../../api/services/bien-ban.service';
import { ChamDiemService } from '../../../api/services/cham-diem.service';
import { toVietnameseMessage } from '../../../core/http/problem-details';
import { luuTepVeMay } from '../../tep/tai-tep';
import { HoiDongTepService } from './hoi-dong-tep.service';

/** Buổi bảo vệ đang thao tác: chỉ cần mã buổi và SV để hiện tiêu đề. */
export interface BuoiBaoVe {
  id: number;
  maSV?: string;
  hoTen?: string;
}

/** Thao tác biên bản được hiện theo chức danh (server vẫn kiểm: Thư ký lập, Chủ tịch xác nhận). */
export interface QuyenBienBan {
  lap: boolean;
  xacNhan: boolean;
}

export const TEN_CHUC_DANH: Record<string, string> = {
  ChuTich: 'Chủ tịch',
  ThuKy: 'Thư ký',
  UyVien: 'Ủy viên',
};

/**
 * Ba ngăn kéo thao tác trên một buổi bảo vệ, dùng chung cho trang «Hội đồng & bảo vệ» của thành viên và trang chấm điểm của PĐT:
 * phiếu điểm của tôi (nháp, nộp – E09), Thư ký nhập hộ (E11), biên bản (Thư ký lập, Chủ tịch xác nhận chênh lệch – E10, PDF).
 * Cha gọi `moPhieu` / `moNhapHo` / `moBienBan`; sau mỗi lần ghi thành công phát `daThayDoi` (mã buổi) để cha tải lại tình trạng.
 * Lỗi nghiệp vụ hiện ngay trong ngăn kéo đang mở.
 */
@Component({
  selector: 'app-phieu-bien-ban-drawers',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    NzAlertModule,
    NzButtonModule,
    NzDrawerModule,
    NzInputNumberModule,
    NzSelectModule,
    NzSwitchModule,
  ],
  template: `
    <nz-drawer
      [nzVisible]="drawerPhieu()"
      [nzTitle]="'Phiếu điểm của tôi' + tieuDeSv()"
      [nzWidth]="440"
      (nzOnClose)="drawerPhieu.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Điểm 0–10, tối đa một chữ số thập phân. Nhận xét bắt buộc khi nộp (E09). Đã nộp thì khóa.
        </p>
        @if (loi(); as l) {
          <nz-alert nzType="error" nzShowIcon [nzMessage]="l" class="loi" />
        }
        @if (phieuCt()?.daNop) {
          <nz-alert
            nzType="info"
            nzShowIcon
            nzMessage="Phiếu đã nộp, không sửa được."
            class="loi"
          />
        }
        <form [formGroup]="formPhieu" class="cot">
          <label
            >Điểm
            <nz-input-number
              formControlName="diem"
              aria-label="Điểm"
              [nzMin]="0"
              [nzMax]="10"
              [nzPrecision]="1"
              [nzStep]="0.1"
          /></label>
          <label
            >Nhận xét
            <textarea rows="4" formControlName="nhanXet" aria-label="Nhận xét"></textarea>
          </label>
          <div class="e09">
            <nz-switch formControlName="svKhongGiaiTrinhDuoc" />
            <span>SV không giải trình được số liệu</span>
          </div>
          <p class="hint">
            Nhận xét bắt buộc khi nộp nếu điểm dưới ngưỡng đạt, hoặc khi đánh cờ này.
          </p>
        </form>
        <div class="nut">
          <button nz-button [disabled]="dangLuu() || phieuCt()?.daNop" (click)="luuPhieu(false)">
            Lưu nháp
          </button>
          <button
            nz-button
            nzType="primary"
            [disabled]="dangLuu() || phieuCt()?.daNop"
            (click)="luuPhieu(true)"
          >
            Nộp phiếu
          </button>
        </div>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerNhapHo()"
      [nzTitle]="'Thư ký nhập hộ (E11)' + tieuDeSv()"
      [nzWidth]="440"
      (nzOnClose)="drawerNhapHo.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Chỉ nhập hộ cho thành viên có mặt chưa nộp phiếu. Phiếu được đánh dấu "nhập hộ".
        </p>
        @if (loi(); as l) {
          <nz-alert nzType="error" nzShowIcon [nzMessage]="l" class="loi" />
        }
        <form [formGroup]="formNhapHo" class="cot">
          <label
            >Thành viên
            <nz-select formControlName="thanhVienId" style="width: 100%">
              @for (tv of thanhVienCoMat(); track tv.id) {
                <nz-option
                  [nzValue]="tv.id"
                  [nzLabel]="tv.hoTen + ' – ' + tenChucDanh(tv.chucDanh)"
                />
              }
            </nz-select>
          </label>
          <label
            >Điểm
            <nz-input-number
              formControlName="diem"
              [nzMin]="0"
              [nzMax]="10"
              [nzPrecision]="1"
              [nzStep]="0.1"
          /></label>
          <label>Nhận xét <textarea rows="3" formControlName="nhanXet"></textarea></label>
          <div class="e09">
            <nz-switch formControlName="svKhongGiaiTrinhDuoc" />
            <span>SV không giải trình được số liệu</span>
          </div>
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuNhapHo()">
          Nhập hộ và nộp
        </button>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerBienBan()"
      [nzTitle]="'Biên bản buổi bảo vệ' + tieuDeSv()"
      [nzWidth]="480"
      (nzOnClose)="drawerBienBan.set(false)"
    >
      <ng-container *nzDrawerContent>
        @if (loi(); as l) {
          <nz-alert nzType="error" nzShowIcon [nzMessage]="l" class="loi" />
        }
        @if (bienBanCt(); as bb) {
          <p>
            Chênh lệch điểm lớn nhất:
            <strong>{{ bb.chenhLechMax | number: '1.1-1' : 'vi' }}</strong> (ngưỡng
            {{ bb.nguongChenhLech | number: '1.1-1' : 'vi' }}).
          </p>
          @if (bb.canChuTichXacNhan) {
            <nz-alert
              nzType="warning"
              nzShowIcon
              class="loi"
              [nzMessage]="
                bb.chuTichXacNhan
                  ? 'Chủ tịch đã xác nhận chênh lệch (E10).'
                  : 'Chênh lệch từ ngưỡng: Chủ tịch cần xác nhận trước khi chốt (E10).'
              "
            />
          }
        } @else if (!quyenBienBan().lap) {
          <p class="hint">Thư ký chưa lập biên bản cho buổi này.</p>
        }
        @if (quyenBienBan().lap) {
          <form [formGroup]="formBienBan" class="cot">
            <label
              >Nội dung biên bản
              <textarea
                rows="6"
                formControlName="noiDung"
                aria-label="Nội dung biên bản"
              ></textarea>
            </label>
          </form>
        } @else if (bienBanCt(); as bb) {
          <div class="noi-dung">{{ bb.noiDung }}</div>
        }
        <div class="nut">
          @if (quyenBienBan().lap) {
            <button nz-button [disabled]="dangLuu()" (click)="luuBienBan()">
              Lưu biên bản (Thư ký)
            </button>
          }
          @if (quyenBienBan().xacNhan) {
            <button
              nz-button
              nzType="primary"
              [disabled]="dangLuu() || !bienBanCt() || bienBanCt()?.chuTichXacNhan"
              (click)="xacNhanBienBan()"
            >
              Chủ tịch xác nhận
            </button>
          }
          @if (bienBanCt()) {
            <button nz-button [disabled]="dangLuu()" (click)="taiPdf()">Tải PDF</button>
          }
        </div>
      </ng-container>
    </nz-drawer>
  `,
  styles: `
    .cot {
      display: grid;
      gap: 12px;
      margin-bottom: 16px;
    }
    .nut {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }
    .hint {
      color: var(--upm-muted);
    }
    .loi {
      margin-bottom: 12px;
    }
    .e09 {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .noi-dung {
      white-space: pre-wrap;
      padding: 12px;
      margin-bottom: 16px;
      border: 1px solid var(--upm-border);
      border-radius: 8px;
      background: var(--upm-bg);
    }
    textarea {
      width: 100%;
    }
  `,
})
export class PhieuBienBanDrawers {
  private readonly chamApi = inject(ChamDiemService);
  private readonly bbApi = inject(BienBanService);
  private readonly tepApi = inject(HoiDongTepService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  /** Đã ghi thành công trên buổi này (phiếu, nhập hộ, biên bản) – cha tải lại tình trạng. */
  readonly daThayDoi = output<number>();

  readonly lichChon = signal<BuoiBaoVe | null>(null);
  readonly phieuCt = signal<PhieuDiemItem | null>(null);
  readonly bienBanCt = signal<BienBanItem | null>(null);
  readonly thanhVienCoMat = signal<ThanhVienHoiDongItem[]>([]);
  readonly quyenBienBan = signal<QuyenBienBan>({ lap: true, xacNhan: true });
  readonly loi = signal<string | null>(null);
  readonly dangLuu = signal(false);
  readonly drawerPhieu = signal(false);
  readonly drawerNhapHo = signal(false);
  readonly drawerBienBan = signal(false);

  readonly formPhieu = new FormGroup({
    diem: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0),
      Validators.max(10),
    ]),
    nhanXet: new FormControl('', { nonNullable: true }),
    svKhongGiaiTrinhDuoc: new FormControl(false, { nonNullable: true }),
  });
  readonly formNhapHo = new FormGroup({
    thanhVienId: new FormControl<number | null>(null, [Validators.required]),
    diem: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0),
      Validators.max(10),
    ]),
    // E09: nhận xét bắt buộc khi điểm dưới ngưỡng hoặc có cờ; server kiểm và trả lỗi nghiệp vụ.
    nhanXet: new FormControl('', { nonNullable: true }),
    svKhongGiaiTrinhDuoc: new FormControl(false, { nonNullable: true }),
  });
  readonly formBienBan = new FormGroup({
    noiDung: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  protected tieuDeSv(): string {
    const l = this.lichChon();
    return l?.maSV ? ` – ${l.maSV}${l.hoTen ? ' ' + l.hoTen : ''}` : '';
  }

  protected tenChucDanh(ma: string): string {
    return TEN_CHUC_DANH[ma] ?? ma;
  }

  moPhieu(l: BuoiBaoVe): void {
    this.lichChon.set(l);
    this.loi.set(null);
    this.chamApi
      .phieuCuaToi({ id: l.id })
      .pipe(
        catchError((e: unknown) => {
          this.loi.set(thongBao(e));
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((p) => {
        this.phieuCt.set(p);
        this.formPhieu.reset({
          diem: p?.diem ?? null,
          nhanXet: p?.nhanXet ?? '',
          svKhongGiaiTrinhDuoc: p?.svKhongGiaiTrinhDuoc ?? false,
        });
        this.drawerPhieu.set(true);
      });
  }

  luuPhieu(nop: boolean): void {
    const l = this.lichChon();
    if (!l) return;
    const v = this.formPhieu.getRawValue();
    if (v.diem === null) {
      this.loi.set('Nhập điểm trước khi lưu.');
      return;
    }
    this.dangLuu.set(true);
    this.loi.set(null);
    this.chamApi
      .phieuLuu({
        id: l.id,
        body: {
          diem: v.diem,
          nhanXet: v.nhanXet.trim() || null,
          svKhongGiaiTrinhDuoc: v.svKhongGiaiTrinhDuoc,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (p) => {
          this.phieuCt.set(p);
          if (!nop) {
            this.dangLuu.set(false);
            this.message.success('Đã lưu nháp phiếu.');
            this.daThayDoi.emit(l.id);
            return;
          }
          this.chamApi
            .phieuNop({ id: l.id })
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
              next: (np) => {
                this.dangLuu.set(false);
                this.phieuCt.set(np);
                this.drawerPhieu.set(false);
                this.message.success('Đã nộp phiếu.');
                this.daThayDoi.emit(l.id);
              },
              error: (e: unknown) => this.baoLoi(e),
            });
        },
        error: (e: unknown) => this.baoLoi(e),
      });
  }

  moNhapHo(l: BuoiBaoVe, thanhVienCoMat: ThanhVienHoiDongItem[]): void {
    this.lichChon.set(l);
    this.thanhVienCoMat.set(thanhVienCoMat);
    this.formNhapHo.reset({
      thanhVienId: null,
      diem: null,
      nhanXet: '',
      svKhongGiaiTrinhDuoc: false,
    });
    this.loi.set(null);
    this.drawerNhapHo.set(true);
  }

  luuNhapHo(): void {
    const l = this.lichChon();
    if (!l || this.formNhapHo.invalid) {
      this.loi.set('Chọn thành viên, nhập điểm và nhận xét.');
      return;
    }
    const v = this.formNhapHo.getRawValue();
    this.dangLuu.set(true);
    this.loi.set(null);
    this.chamApi
      .phieuNhapHo({
        id: l.id,
        thanhVienId: v.thanhVienId ?? 0,
        body: {
          diem: v.diem ?? 0,
          nhanXet: v.nhanXet.trim() || null,
          svKhongGiaiTrinhDuoc: v.svKhongGiaiTrinhDuoc,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerNhapHo.set(false);
          this.message.success('Đã nhập hộ phiếu.');
          this.daThayDoi.emit(l.id);
        },
        error: (e: unknown) => this.baoLoi(e),
      });
  }

  moBienBan(l: BuoiBaoVe, quyen: QuyenBienBan = { lap: true, xacNhan: true }): void {
    this.lichChon.set(l);
    this.quyenBienBan.set(quyen);
    this.loi.set(null);
    this.bbApi
      .bienBanLay({ id: l.id })
      .pipe(
        // Chưa lập biên bản → server trả lỗi «chưa có»: hiện form trống (Thư ký) hoặc ghi chú (thành viên khác).
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((bb) => {
        this.bienBanCt.set(bb);
        this.formBienBan.reset({ noiDung: bb?.noiDung ?? '' });
        this.drawerBienBan.set(true);
      });
  }

  luuBienBan(): void {
    const l = this.lichChon();
    if (!l || this.formBienBan.invalid) {
      this.loi.set('Biên bản cần có nội dung.');
      return;
    }
    this.dangLuu.set(true);
    this.loi.set(null);
    this.bbApi
      .bienBanLap({ id: l.id, body: { noiDung: this.formBienBan.getRawValue().noiDung } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bb) => {
          this.dangLuu.set(false);
          this.bienBanCt.set(bb);
          this.message.success('Đã lưu biên bản.');
          this.daThayDoi.emit(l.id);
        },
        error: (e: unknown) => this.baoLoi(e),
      });
  }

  xacNhanBienBan(): void {
    const l = this.lichChon();
    if (!l) return;
    this.dangLuu.set(true);
    this.loi.set(null);
    this.bbApi
      .bienBanXacNhan({ id: l.id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bb) => {
          this.dangLuu.set(false);
          this.bienBanCt.set(bb);
          this.message.success('Chủ tịch đã xác nhận biên bản.');
          this.daThayDoi.emit(l.id);
        },
        error: (e: unknown) => this.baoLoi(e),
      });
  }

  taiPdf(): void {
    const l = this.lichChon();
    if (!l) return;
    this.loi.set(null);
    this.tepApi
      .taiBienBanPdf(l.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.loi.set(thongBao(e)),
      });
  }

  private baoLoi(e: unknown): void {
    this.dangLuu.set(false);
    this.loi.set(thongBao(e));
  }
}

function thongBao(e: unknown): string {
  return e instanceof HttpErrorResponse
    ? toVietnameseMessage(e)
    : 'Không thực hiện được. Thử lại sau.';
}
