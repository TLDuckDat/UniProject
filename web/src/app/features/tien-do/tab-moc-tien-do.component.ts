import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { MocTienDoItem } from '../../api/models/moc-tien-do-item';
import { TienDoService } from '../../api/services/tien-do.service';
import { ngayVn, tenMoc } from './tien-do-nhan';
import { canhBaoAnhHuong, coTheSuaMoc, daQuaHan, homNayIso, kiemTraHanMoi } from './tien-do-moc';

/**
 * Sửa hạn 3 mốc tiến độ. Phòng ĐT sửa mọi mốc; Trưởng BM chỉ sửa mốc chưa qua hạn.
 * Đổi hạn mốc đã có SV nộp → cảnh báo ảnh hưởng trước khi lưu.
 */
@Component({
  selector: 'app-tab-moc-tien-do',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DecimalPipe,
    FormsModule,
    NzAlertModule,
    NzButtonModule,
    NzInputNumberModule,
    NzModalModule,
    NzTableModule,
    NzTagModule,
  ],
  template: `
    <nz-alert
      class="mb"
      nzType="info"
      nzShowIcon
      nzMessage="Hạn mốc phải nằm giữa hạn mốc trước và mốc sau. Mốc đã qua hạn: chỉ Phòng Đào tạo được sửa."
    />

    <nz-table nzSize="small" [nzData]="mocs()" [nzShowPagination]="false" [nzLoading]="dangTai()">
      <thead>
        <tr>
          <th>Mốc</th>
          <th>Hạn</th>
          <th nzAlign="right">Yêu cầu tối thiểu</th>
          <th nzAlign="right">SV đã nộp</th>
          <th>Trạng thái</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        @for (m of mocs(); track m.id) {
          <tr>
            <td>{{ tenMoc(m.maMoc) }}</td>
            <td>{{ ngayVn(m.ngayHan) }}</td>
            <td nzAlign="right">
              {{
                m.yeuCauToiThieuPct !== null && m.yeuCauToiThieuPct !== undefined
                  ? (m.yeuCauToiThieuPct | number: '1.0-0') + '%'
                  : '—'
              }}
            </td>
            <td nzAlign="right">{{ m.soSVDaNop }}</td>
            <td>
              @if (daQua(m)) {
                <nz-tag nzColor="default">Đã qua hạn</nz-tag>
              } @else {
                <nz-tag nzColor="green">Đang mở</nz-tag>
              }
            </td>
            <td>
              @if (coTheSua(m)) {
                <button nz-button nzType="link" (click)="moSua(m)">Sửa hạn</button>
              }
            </td>
          </tr>
        }
      </tbody>
    </nz-table>

    <nz-modal
      [nzVisible]="dangSua() !== null"
      [nzTitle]="'Sửa hạn – ' + tenMocDangSua()"
      nzOkText="Lưu"
      [nzOkDisabled]="!hopLe()"
      [nzOkLoading]="dangLuu()"
      (nzOnCancel)="dangSua.set(null)"
      (nzOnOk)="luu()"
    >
      <ng-container *nzModalContent>
        <label class="nhan" for="han-moi">Hạn mới</label>
        <input id="han-moi" type="date" class="input" [(ngModel)]="hanMoi" />

        @if (dangSua()?.maMoc === 'M2') {
          <label class="nhan" for="yc-moi">Yêu cầu tối thiểu (%)</label>
          <nz-input-number
            id="yc-moi"
            [(ngModel)]="ycMoi"
            [nzMin]="60"
            [nzMax]="70"
            [nzPrecision]="0"
          />
        }

        @if (loiHan(); as loi) {
          <nz-alert class="mt" nzType="error" nzShowIcon [nzMessage]="loi" />
        }
        @if (canhBao(); as cb) {
          <nz-alert class="mt" nzType="warning" nzShowIcon [nzMessage]="cb" />
        }
      </ng-container>
    </nz-modal>
  `,
  styles: `
    .mb {
      display: block;
      margin-bottom: 12px;
    }
    .nhan {
      display: block;
      margin: 12px 0 4px;
    }
    .input {
      width: 100%;
      padding: 4px 11px;
      border: 1px solid #d9d9d9;
      border-radius: 6px;
    }
    .mt {
      display: block;
      margin-top: 12px;
    }
  `,
})
export class TabMocTienDoComponent {
  readonly dotId = input.required<number>();
  /** Phòng Đào tạo (Dot.QuanLy): được sửa mọi mốc. */
  readonly laPhongDaoTao = input(false);
  /** Trưởng Bộ môn (PhanCong.QuanLy): chỉ sửa mốc chưa qua hạn. */
  readonly laTruongBoMon = input(false);

  private readonly api = inject(TienDoService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly tenMoc = tenMoc;
  protected readonly ngayVn = ngayVn;
  protected readonly mocs = signal<MocTienDoItem[]>([]);
  protected readonly dangTai = signal(false);
  protected readonly dangLuu = signal(false);
  protected readonly dangSua = signal<MocTienDoItem | null>(null);
  protected readonly homNay = homNayIso();

  protected hanMoi = '';
  protected ycMoi: number | null = null;

  /** Thông báo lỗi thứ tự mốc cho hạn đang nhập; null nếu hợp lệ. */
  protected readonly loiHan = computed(() => {
    const moc = this.dangSua();
    return moc ? kiemTraHanMoi(moc, this.hanMoi, this.mocs()) : null;
  });
  protected readonly canhBao = computed(() => {
    const moc = this.dangSua();
    if (!moc || !this.hanMoi || this.hanMoi === moc.ngayHan) return null;
    return canhBaoAnhHuong(moc.soSVDaNop);
  });
  protected readonly hopLe = computed(() => this.dangSua() !== null && this.loiHan() === null);

  constructor() {
    effect(() => {
      this.dotId();
      untracked(() => {
        this.tai();
      });
    });
  }

  protected daQua(m: MocTienDoItem): boolean {
    return daQuaHan(m.ngayHan, this.homNay);
  }

  protected coTheSua(m: MocTienDoItem): boolean {
    return coTheSuaMoc(m, this.homNay, this.laPhongDaoTao(), this.laTruongBoMon());
  }

  protected tenMocDangSua(): string {
    const moc = this.dangSua();
    return moc ? tenMoc(moc.maMoc) : '';
  }

  protected moSua(m: MocTienDoItem): void {
    this.hanMoi = m.ngayHan;
    this.ycMoi = m.yeuCauToiThieuPct ?? null;
    this.dangSua.set(m);
  }

  protected luu(): void {
    const moc = this.dangSua();
    if (!moc || !this.hopLe()) return;
    this.dangLuu.set(true);
    this.api
      .tienDoMocCapNhat({
        id: moc.id,
        body: {
          ngayHan: this.hanMoi,
          yeuCauToiThieuPct: moc.maMoc === 'M2' ? this.ycMoi : null,
          moTa: moc.moTa ?? null,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.dangSua.set(null);
          this.message.success('Đã cập nhật hạn mốc.');
          this.tai();
        },
        error: () => this.dangLuu.set(false),
      });
  }

  private tai(): void {
    this.dangTai.set(true);
    this.api
      .tienDoMocDanhSach({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.mocs.set([...ds].sort((a, b) => (a.maMoc < b.maMoc ? -1 : 1)));
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
