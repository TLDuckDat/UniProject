import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  numberAttribute,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzEmptyModule } from 'ng-zorro-antd/empty';
import { NzSpinModule } from 'ng-zorro-antd/spin';
import { NzTableModule } from 'ng-zorro-antd/table';

import type { HoSoLamLaiItem } from '../../api/models/ho-so-lam-lai-item';
import { LamLaiService } from '../../api/services/lam-lai.service';
import { TrangThaiTagComponent } from '../../shared/components/trang-thai-tag/trang-thai-tag.component';

/**
 * PĐT: hồ sơ làm lại trong một đợt (13.3). Mỗi dòng liên kết tới hồ sơ cũ: đợt cũ và lần làm lại.
 */
@Component({
  selector: 'app-lam-lai-dot-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    NzBreadCrumbModule,
    NzCardModule,
    NzEmptyModule,
    NzSpinModule,
    NzTableModule,
    RouterLink,
    TrangThaiTagComponent,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Hồ sơ làm lại</nz-breadcrumb-item>
    </nz-breadcrumb>

    <section class="page-head">
      <div>
        <h2>Hồ sơ làm lại trong đợt</h2>
        <p>
          Sinh viên đăng ký làm lại từ đợt trước (PHAI_LAM_LAI hoặc KHONG_DU_DK). Mỗi dòng nêu hồ sơ
          cũ: đợt cũ và lần làm lại.
        </p>
      </div>
    </section>

    <nz-spin [nzSpinning]="dangTai()">
      <nz-card>
        <nz-table nzSize="small" [nzData]="ds()" [nzShowPagination]="false">
          <thead>
            <tr>
              <th>MSSV</th>
              <th>Họ tên</th>
              <th>Lần làm lại</th>
              <th>Trạng thái</th>
              <th>Hồ sơ cũ</th>
            </tr>
          </thead>
          <tbody>
            @for (h of ds(); track h.id) {
              <tr>
                <td>{{ h.maSV }}</td>
                <td>{{ h.hoTen }}</td>
                <td>{{ h.lanLamLai }}</td>
                <td><app-trang-thai-tag [trangThai]="h.trangThai" /></td>
                <td>
                  <a [routerLink]="['/dot-datn', h.dotCuId]">{{ h.maDotCu }}</a>
                  <span class="phu"> · hồ sơ #{{ h.hoSoTruocId }}</span>
                </td>
              </tr>
            } @empty {
              @if (!dangTai()) {
                <tr>
                  <td colspan="5">
                    <nz-empty nzNotFoundContent="Chưa có hồ sơ làm lại trong đợt này." />
                  </td>
                </tr>
              }
            }
          </tbody>
        </nz-table>
      </nz-card>
    </nz-spin>
  `,
  styles: `
    .phu {
      color: rgba(0, 0, 0, 0.55);
    }
  `,
})
export class LamLaiDotPage {
  readonly id = input.required({ transform: numberAttribute });

  private readonly api = inject(LamLaiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly ds = signal<HoSoLamLaiItem[]>([]);
  protected readonly dangTai = signal(false);

  constructor() {
    effect(() => {
      this.tai(this.id());
    });
  }

  private tai(dotId: number): void {
    this.dangTai.set(true);
    this.api
      .dotHoSoLamLai({ id: dotId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.ds.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
