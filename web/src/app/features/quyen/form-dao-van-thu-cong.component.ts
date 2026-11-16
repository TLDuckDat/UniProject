import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';

import type { CauHinhDaoVanItem } from '../../api/models/cau-hinh-dao-van-item';
import type { HoSoTienDoItem } from '../../api/models/ho-so-tien-do-item';
import type { KiemTraDaoVanItem } from '../../api/models/kiem-tra-dao-van-item';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { TienDoService } from '../../api/services/tien-do.service';
import { tyLeVuotNguong, thongBaoVuotNguong } from './dao-van-nhan';

/**
 * Nhập tay kết quả đạo văn (khi không dùng quét tự động). Form chỉ hiện khi khoa × chương trình
 * của SV đã bật kiểm tra (ThamSoDaoVan.Bat). Vượt ngưỡng → cảnh báo đỏ (D11), server cũng chặn bảo vệ.
 */
@Component({
  selector: 'app-form-dao-van-thu-cong',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    NzAlertModule,
    NzButtonModule,
    NzInputModule,
    NzInputNumberModule,
    NzSelectModule,
  ],
  template: `
    <div class="chon">
      <span>Sinh viên:</span>
      <nz-select
        class="sv"
        [ngModel]="svTrongDotId()"
        (ngModelChange)="chonSv($event)"
        nzPlaceHolder="Chọn sinh viên"
        aria-label="Chọn sinh viên để nhập đạo văn"
      >
        @for (h of hoSo(); track h.svTrongDotId) {
          <nz-option [nzValue]="h.svTrongDotId" [nzLabel]="h.maSV + ' – ' + h.hoTen" />
        }
      </nz-select>
    </div>

    @if (cauHinh(); as ch) {
      @if (!ch.bat) {
        <nz-alert
          nzType="info"
          nzShowIcon
          nzMessage="Khoa × chương trình của sinh viên này chưa bật kiểm tra đạo văn (ThamSoDaoVan)."
        />
      } @else {
        <div class="form">
          <label class="nhan" for="phan-mem">Phần mềm quét</label>
          <input
            id="phan-mem"
            nz-input
            maxlength="100"
            [ngModel]="phanMem()"
            (ngModelChange)="phanMem.set($event)"
            placeholder="Ví dụ: Turnitin (khoa)"
          />

          <label class="nhan" for="ty-le">Tỉ lệ trùng (%)</label>
          <nz-input-number
            id="ty-le"
            [ngModel]="tyLe()"
            (ngModelChange)="tyLe.set($event)"
            [nzMin]="0"
            [nzMax]="100"
            [nzPrecision]="2"
            [nzStep]="0.5"
          />
          <span class="phu">Ngưỡng áp dụng: {{ ch.nguongApDungPct ?? '—' }}%</span>

          @if (vuotNguongTamThoi()) {
            <nz-alert
              class="mt"
              nzType="error"
              nzShowIcon
              nzMessage="Vượt ngưỡng – chặn bảo vệ (D11)"
              [nzDescription]="noiDungVuot()"
            />
          }

          <div class="hanh-dong">
            <button
              nz-button
              nzType="primary"
              [disabled]="!hopLe()"
              [nzLoading]="dangLuu()"
              (click)="luu()"
            >
              Lưu kết quả
            </button>
          </div>

          @if (ketQua(); as kq) {
            @if (kq.vuotNguong) {
              <nz-alert
                class="mt"
                nzType="error"
                nzShowIcon
                nzMessage="Vượt ngưỡng – chặn bảo vệ (D11)"
                [nzDescription]="thongBaoVuotNguong(kq.tyLeTrungPct, kq.nguongApDungPct)"
              />
            } @else {
              <nz-alert
                class="mt"
                nzType="success"
                nzShowIcon
                [nzMessage]="
                  'Đã lưu: ' + kq.tyLeTrungPct + '% (dưới ngưỡng ' + kq.nguongApDungPct + '%).'
                "
              />
            }
          }
        </div>
      }
    }
  `,
  styles: `
    .chon {
      display: flex;
      align-items: center;
      gap: 8px;
      margin-bottom: 12px;
    }
    .sv {
      min-width: 320px;
    }
    .form {
      max-width: 480px;
    }
    .nhan {
      display: block;
      margin: 12px 0 4px;
    }
    .phu {
      display: block;
      margin-top: 4px;
      color: rgba(0, 0, 0, 0.55);
      font-size: 12px;
    }
    .mt {
      display: block;
      margin-top: 12px;
    }
    .hanh-dong {
      margin-top: 12px;
    }
  `,
})
export class FormDaoVanThuCongComponent implements OnInit {
  readonly dotId = input.required<number>();

  private readonly tienDo = inject(TienDoService);
  private readonly api = inject(QuyenDocDuyetService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly thongBaoVuotNguong = thongBaoVuotNguong;
  protected readonly hoSo = signal<HoSoTienDoItem[]>([]);
  protected readonly svTrongDotId = signal<number | null>(null);
  protected readonly cauHinh = signal<CauHinhDaoVanItem | null>(null);
  protected readonly ketQua = signal<KiemTraDaoVanItem | null>(null);
  protected readonly dangLuu = signal(false);

  protected readonly phanMem = signal('');
  protected readonly tyLe = signal<number | null>(null);

  /** Đang nhập: tỉ lệ vượt ngưỡng áp dụng → cảnh báo ngay, chưa cần lưu. */
  protected readonly vuotNguongTamThoi = computed(() => {
    const ch = this.cauHinh();
    return (
      ch !== null && ch.nguongApDungPct != null && tyLeVuotNguong(this.tyLe(), ch.nguongApDungPct)
    );
  });

  protected readonly hopLe = computed(
    () => this.svTrongDotId() !== null && this.phanMem().trim().length > 0 && this.tyLe() !== null,
  );

  ngOnInit(): void {
    this.tienDo
      .tienDoBoMonDanhSach({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.hoSo.set(ds));
  }

  protected noiDungVuot(): string {
    const ch = this.cauHinh();
    return ch?.nguongApDungPct != null
      ? thongBaoVuotNguong(this.tyLe() ?? 0, ch.nguongApDungPct)
      : '';
  }

  protected chonSv(svId: number | null): void {
    this.svTrongDotId.set(svId);
    this.ketQua.set(null);
    this.cauHinh.set(null);
    if (svId === null) return;
    this.api
      .quyenCauHinhDaoVan({ id: svId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ch) => this.cauHinh.set(ch));
  }

  protected luu(): void {
    const id = this.svTrongDotId();
    if (id === null || !this.hopLe() || this.tyLe() === null) return;
    this.dangLuu.set(true);
    this.api
      .quyenNhapTayDaoVan({
        id,
        body: { phanMemQuet: this.phanMem().trim(), tyLeTrungPct: this.tyLe() ?? 0 },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => {
          this.dangLuu.set(false);
          this.ketQua.set(kq);
          this.message.success('Đã lưu kết quả đạo văn.');
        },
        error: () => this.dangLuu.set(false),
      });
  }
}
