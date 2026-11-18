import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzMessageService } from 'ng-zorro-antd/message';

import type { TrangThaiSvTrongDot } from '../../api/models/trang-thai-sv-trong-dot';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

/**
 * SV nộp bản cuối (PDF) sau bảo vệ đạt (T21): khi hồ sơ DAT hoặc đang chờ bản cuối. Nộp lại được khi GVHD yêu cầu.
 * Phát sự kiện «daNop» để trang cha tải lại trạng thái hồ sơ.
 */
@Component({
  selector: 'app-ban-cuoi-sv',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [NzAlertModule, NzButtonModule],
  template: `
    @if (hienThi()) {
      <h4>Bản cuối (sau bảo vệ)</h4>
      @if (trangThai() === 'CHO_BAN_CUOI') {
        <nz-alert
          class="mb"
          nzType="info"
          nzShowIcon
          nzMessage="Đã nộp bản cuối. Đang chờ GVHD xác nhận và Thư viện tiếp nhận. Có thể nộp lại nếu GVHD yêu cầu."
        />
      } @else {
        <nz-alert
          class="mb"
          nzType="success"
          nzShowIcon
          nzMessage="Hồ sơ đã đạt. Nộp bản cuối (PDF) để GVHD xác nhận và Thư viện tiếp nhận."
        />
      }
      <div class="chon">
        <input #chonFile type="file" accept=".pdf" (change)="chon($event)" />
        <button
          nz-button
          nzType="primary"
          [disabled]="!fileDaChon()"
          [nzLoading]="dangNop()"
          (click)="nop()"
        >
          Nộp bản cuối
        </button>
      </div>
    }
  `,
  styles: `
    .mb {
      display: block;
      margin-bottom: 12px;
    }
    .chon {
      display: flex;
      gap: 12px;
      align-items: center;
      margin-bottom: 16px;
    }
    h4 {
      margin: 16px 0 8px;
    }
  `,
})
export class BanCuoiSvComponent {
  readonly svTrongDotId = input<number | null>(null);
  readonly trangThai = input<TrangThaiSvTrongDot | null>(null);

  /** Sau khi nộp thành công: trang cha tải lại hồ sơ (trạng thái đổi sang CHO_BAN_CUOI). */
  readonly daNop = output<void>();

  private readonly api = inject(QuyenDocDuyetService);
  private readonly message = inject(NzMessageService);
  private readonly gioiHanTep = inject(GioiHanTepService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly fileDaChon = signal<File | null>(null);
  protected readonly dangNop = signal(false);

  protected hienThi(): boolean {
    const t = this.trangThai();
    return this.svTrongDotId() !== null && (t === 'DAT' || t === 'CHO_BAN_CUOI');
  }

  protected chon(e: Event): void {
    const f = (e.target as HTMLInputElement).files?.[0] ?? null;
    if (!f) return;
    if (!/\.pdf$/i.test(f.name)) {
      this.message.warning('Bản cuối phải là file PDF.');
      this.fileDaChon.set(null);
      return;
    }
    // Quyển ĐATN có giới hạn dung lượng riêng (Phần 15.4): kiểm trước khi cho nộp.
    this.gioiHanTep
      .kiemFile(f, 'QuyenDATN')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((loi) => {
        if (loi) {
          this.message.error(loi);
          this.fileDaChon.set(null);
          return;
        }
        this.fileDaChon.set(f);
      });
  }

  protected nop(): void {
    const id = this.svTrongDotId();
    const f = this.fileDaChon();
    if (id === null || !f) return;

    this.dangNop.set(true);
    this.api
      .quyenNopBanCuoi({ id, body: { File: f } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangNop.set(false);
          this.fileDaChon.set(null);
          this.message.success('Đã nộp bản cuối.');
          this.daNop.emit();
        },
        error: (e: unknown) => {
          this.dangNop.set(false);
          this.message.error(thongBaoLoi(e));
        },
      });
  }
}
