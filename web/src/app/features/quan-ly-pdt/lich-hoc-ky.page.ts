import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzPopconfirmModule } from 'ng-zorro-antd/popconfirm';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';

import type { LichHocKyItem } from '../../api/models/lich-hoc-ky-item';
import type { LichHocKyRequest } from '../../api/models/lich-hoc-ky-request';
import { LichHocKyService } from '../../api/services/lich-hoc-ky.service';
import { AuthService } from '../../core/auth/auth.service';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

/** Nhãn học kỳ: 3 là học kỳ hè (O10: có tính là «học kỳ liền kề» hay không đang chờ BA). */
export function nhanHocKy(hk: number): string {
  return hk === 3 ? 'Học kỳ hè' : `Học kỳ ${hk}`;
}

/** Năm học dạng NNNN-NNNN liên tiếp (2026-2027). */
const NAM_HOC = /^(\d{4})-(\d{4})$/;

/**
 * Lịch học kỳ theo cơ sở (D01): ngày kết thúc học kỳ quyết định hạn HOAN_BAO_VE, và mở đợt cần có sẵn học kỳ liền kề.
 * Phòng ĐT quản lý (quyền hẹp LichHocKy.QuanLy); mọi thay đổi ghi AuditLog ở máy chủ.
 */
@Component({
  selector: 'app-lich-hoc-ky-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    NzAlertModule,
    NzButtonModule,
    NzDrawerModule,
    NzFormModule,
    NzInputModule,
    NzPopconfirmModule,
    NzSelectModule,
    NzTableModule,
    HuongDanNoteComponent,
  ],
  template: `
    <section class="page-head">
      <h1>Lịch học kỳ</h1>
      @if (coSoList().length > 1) {
        <nz-select
          class="chon-co-so"
          [ngModel]="coSoId()"
          (ngModelChange)="doiCoSo($event)"
          nzPlaceHolder="Chọn cơ sở"
          aria-label="Cơ sở"
        >
          @for (cs of coSoList(); track cs.id) {
            <nz-option [nzValue]="cs.id" [nzLabel]="cs.tenCoSo" />
          }
        </nz-select>
      }
      <button nz-button nzType="primary" [disabled]="coSoId() === null" (click)="moForm(null)">
        Thêm học kỳ
      </button>
    </section>
    <app-huong-dan-note muc="lich-hoc-ky" />
    <nz-alert
      nzType="info"
      nzShowIcon
      nzMessage="Ngày kết thúc học kỳ dùng làm hạn hoãn bảo vệ (hết học kỳ liền kề, D01). Mở đợt bị chặn nếu chưa có học kỳ liền kề của đợt."
    />

    <nz-table
      class="bang"
      nzSize="small"
      [nzData]="ds()"
      [nzLoading]="dangTai()"
      [nzShowPagination]="false"
    >
      <thead>
        <tr>
          <th>Năm học</th>
          <th>Học kỳ</th>
          <th>Bắt đầu</th>
          <th>Kết thúc</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        @for (l of ds(); track l.id) {
          <tr>
            <td>{{ l.namHoc }}</td>
            <td>{{ nhan(l.hocKy) }}</td>
            <td>{{ l.ngayBatDau | date: 'dd/MM/yyyy' }}</td>
            <td>{{ l.ngayKetThuc | date: 'dd/MM/yyyy' }}</td>
            <td class="thao-tac">
              <button nz-button nzType="link" (click)="moForm(l)">Sửa</button>
              <button
                nz-button
                nzType="link"
                nzDanger
                nz-popconfirm
                nzPopconfirmTitle="Xóa học kỳ này?"
                (nzOnConfirm)="xoa(l)"
              >
                Xóa
              </button>
            </td>
          </tr>
        }
      </tbody>
    </nz-table>

    <nz-drawer
      [nzVisible]="drawerMo()"
      [nzTitle]="dangSua() ? 'Sửa học kỳ' : 'Thêm học kỳ'"
      [nzWidth]="420"
      (nzOnClose)="drawerMo.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form nz-form nzLayout="vertical" [formGroup]="form" (ngSubmit)="luu()">
          <nz-form-item>
            <nz-form-label nzRequired nzFor="lhk-nam-hoc">Năm học</nz-form-label>
            <nz-form-control nzErrorTip="Năm học dạng NNNN-NNNN liên tiếp, ví dụ 2026-2027.">
              <input nz-input id="lhk-nam-hoc" formControlName="namHoc" placeholder="2026-2027" />
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired nzFor="lhk-hoc-ky">Học kỳ</nz-form-label>
            <nz-form-control>
              <nz-select nzId="lhk-hoc-ky" formControlName="hocKy">
                <nz-option [nzValue]="1" nzLabel="Học kỳ 1" />
                <nz-option [nzValue]="2" nzLabel="Học kỳ 2" />
                <nz-option [nzValue]="3" nzLabel="Học kỳ hè" />
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired nzFor="lhk-bat-dau">Ngày bắt đầu</nz-form-label>
            <nz-form-control nzErrorTip="Chọn ngày bắt đầu.">
              <input nz-input id="lhk-bat-dau" type="date" formControlName="ngayBatDau" />
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired nzFor="lhk-ket-thuc">Ngày kết thúc</nz-form-label>
            <nz-form-control nzErrorTip="Chọn ngày kết thúc.">
              <input nz-input id="lhk-ket-thuc" type="date" formControlName="ngayKetThuc" />
            </nz-form-control>
          </nz-form-item>
          @if (loiForm(); as l) {
            <nz-alert class="loi-form" nzType="error" [nzMessage]="l" />
          }
          <div class="form-actions">
            <button nz-button type="button" (click)="drawerMo.set(false)">Hủy</button>
            <button nz-button nzType="primary" type="submit" [disabled]="dangLuu()">Lưu</button>
          </div>
        </form>
      </ng-container>
    </nz-drawer>
  `,
  styles: `
    .page-head {
      display: flex;
      gap: 12px;
      align-items: center;
      margin-bottom: 12px;
      flex-wrap: wrap;
    }
    .page-head h1 {
      margin: 0 auto 0 0;
      font-size: 20px;
    }
    .chon-co-so {
      min-width: 200px;
    }
    .bang {
      margin-top: 12px;
    }
    .thao-tac {
      white-space: nowrap;
    }
    .loi-form {
      margin-bottom: 12px;
    }
    .form-actions {
      display: flex;
      justify-content: flex-end;
      gap: 8px;
    }
  `,
})
export class LichHocKyPage {
  private readonly api = inject(LichHocKyService);
  private readonly auth = inject(AuthService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly nhan = nhanHocKy;
  readonly coSoList = this.auth.coSoDuocPhep;
  readonly coSoId = signal<number | null>(this.auth.coSoDangLamViec()?.id ?? null);
  readonly lich = signal<LichHocKyItem[]>([]);
  readonly ds = computed(() =>
    [...this.lich()].sort((a, b) => a.namHoc.localeCompare(b.namHoc) || a.hocKy - b.hocKy),
  );
  readonly dangTai = signal(false);
  readonly dangLuu = signal(false);
  readonly drawerMo = signal(false);
  readonly dangSua = signal<LichHocKyItem | null>(null);
  readonly loiForm = signal<string | null>(null);

  readonly form = this.fb.group({
    namHoc: this.fb.control('', [Validators.required, Validators.pattern(NAM_HOC)]),
    hocKy: this.fb.control(1, [Validators.required]),
    ngayBatDau: this.fb.control('', [Validators.required]),
    ngayKetThuc: this.fb.control('', [Validators.required]),
  });

  constructor() {
    if (this.coSoId() !== null) this.tai();
  }

  doiCoSo(id: number | null): void {
    this.coSoId.set(id);
    this.tai();
  }

  moForm(l: LichHocKyItem | null): void {
    this.dangSua.set(l);
    this.loiForm.set(null);
    this.form.reset({
      namHoc: l?.namHoc ?? '',
      hocKy: l?.hocKy ?? 1,
      ngayBatDau: l?.ngayBatDau ?? '',
      ngayKetThuc: l?.ngayKetThuc ?? '',
    });
    this.drawerMo.set(true);
  }

  /** Kiểm phía client (server vẫn là nguồn chuẩn): năm học liên tiếp, bắt đầu trước kết thúc. */
  kiemTraForm(): string | null {
    const v = this.form.getRawValue();
    const m = NAM_HOC.exec(v.namHoc.trim());
    if (!m || Number(m[2]) !== Number(m[1]) + 1) {
      return 'Năm học phải có dạng NNNN-NNNN liên tiếp (ví dụ 2026-2027).';
    }
    if (!v.ngayBatDau || !v.ngayKetThuc) return 'Nhập đủ ngày bắt đầu và ngày kết thúc.';
    if (v.ngayBatDau >= v.ngayKetThuc) return 'Ngày bắt đầu phải trước ngày kết thúc.';
    return null;
  }

  luu(): void {
    const coSo = this.coSoId();
    if (coSo === null) return;
    const loi = this.kiemTraForm();
    this.loiForm.set(loi);
    if (loi) return;
    const v = this.form.getRawValue();
    const cu = this.dangSua();
    const body: LichHocKyRequest = {
      coSoId: cu?.coSoId ?? coSo,
      namHoc: v.namHoc.trim(),
      hocKy: v.hocKy,
      ngayBatDau: v.ngayBatDau,
      ngayKetThuc: v.ngayKetThuc,
    };
    const goi = cu
      ? this.api.lichHocKyCapNhat({ id: cu.id, body })
      : this.api.lichHocKyTao({ body });
    this.dangLuu.set(true);
    goi.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.dangLuu.set(false);
        this.drawerMo.set(false);
        this.message.success('Đã lưu lịch học kỳ.');
        this.tai();
      },
      error: (e: unknown) => {
        this.dangLuu.set(false);
        this.loiForm.set(thongBaoLoi(e));
      },
    });
  }

  xoa(l: LichHocKyItem): void {
    this.api
      .lichHocKyXoa({ id: l.id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.message.success('Đã xóa học kỳ.');
          this.tai();
        },
        error: (e: unknown) => this.message.error(thongBaoLoi(e)),
      });
  }

  private tai(): void {
    const coSo = this.coSoId();
    if (coSo === null) {
      this.lich.set([]);
      return;
    }
    this.dangTai.set(true);
    this.api
      .lichHocKyDanhSach({ coSoId: coSo })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.lich.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
