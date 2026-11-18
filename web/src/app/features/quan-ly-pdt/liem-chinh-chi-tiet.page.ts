import { DatePipe } from '@angular/common';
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
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import type { Observable } from 'rxjs';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { HoSoLiemChinhChiTietItem } from '../../api/models/ho-so-liem-chinh-chi-tiet-item';
import type { HoSoLiemChinhItem } from '../../api/models/ho-so-liem-chinh-item';
import { LiemChinhService } from '../../api/services/liem-chinh.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import { tenLoaiBanQuyen, tenTrangThaiLiemChinh } from './quan-ly-pdt.helpers';

/** Hồ sơ liêm chính (Phần 13.6): PĐT ghi nhận, kết luận một lần; xem các phiên bản quyển theo băm SHA-256. */
@Component({
  selector: 'app-liem-chinh-chi-tiet-page',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzInputModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item>Quản lý PĐT</nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a routerLink="/quan-ly-pdt/liem-chinh">Hồ sơ liêm chính</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Chi tiết</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Hồ sơ liêm chính</h1>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    @if (chiTiet(); as ct) {
      <section class="thong-tin">
        <p>
          <strong>{{ ct.hoSo.maSV }}</strong> – {{ ct.hoSo.hoTen }}
        </p>
        <p>
          Trạng thái:
          <nz-tag [nzColor]="ct.hoSo.trangThai === 'DangXuLy' ? 'processing' : 'default'">
            {{ tenTrangThai(ct.hoSo.trangThai) }}
          </nz-tag>
          @if (ct.hoSo.hauKiemSauTotNghiep) {
            <nz-tag nzColor="purple">Hậu kiểm sau tốt nghiệp</nz-tag>
          }
        </p>
        <p>Mở ngày {{ ct.hoSo.ngayMo | date: 'dd/MM/yyyy' }}: {{ ct.hoSo.lyDoMo }}</p>
        @if (ct.hoSo.ghiNhan) {
          <p><strong>Ghi nhận:</strong> {{ ct.hoSo.ghiNhan }}</p>
        }
        @if (ct.hoSo.trangThai === 'DaKetLuan') {
          <p>
            <strong>Kết luận:</strong>
            <nz-tag [nzColor]="ct.hoSo.coViPham ? 'error' : 'success'">
              {{ ct.hoSo.coViPham ? 'Vi phạm liêm chính' : 'Không vi phạm' }}
            </nz-tag>
            {{ ct.hoSo.ketLuan }}
          </p>
        }
      </section>

      @if (dangXuLy()) {
        <section class="bieu-mau">
          <h2>Ghi nhận</h2>
          <form [formGroup]="formGhiNhan" (ngSubmit)="ghiNhan()" class="khoi">
            <textarea
              nz-input
              formControlName="noiDung"
              rows="3"
              placeholder="Nội dung ghi nhận"
            ></textarea>
            <div class="hang-nut">
              <button nz-button nzType="default" type="submit" [nzLoading]="dangLuu()">
                Lưu ghi nhận
              </button>
            </div>
          </form>

          <h2>Kết luận</h2>
          <form [formGroup]="formKetLuan" (ngSubmit)="ketLuan()" class="khoi">
            <nz-select formControlName="coViPham" style="max-width: 320px">
              <nz-option [nzValue]="true" nzLabel="Vi phạm liêm chính"></nz-option>
              <nz-option [nzValue]="false" nzLabel="Không vi phạm"></nz-option>
            </nz-select>
            <textarea
              nz-input
              formControlName="ketLuan"
              rows="3"
              placeholder="Nội dung kết luận (bắt buộc)"
            ></textarea>
            <p class="phu">Kết luận chỉ ghi một lần. Vi phạm là đầu vào G05 khi RuleSet bật.</p>
            <div class="hang-nut">
              <button nz-button nzType="primary" nzDanger type="submit" [nzLoading]="dangLuu()">
                Lưu kết luận
              </button>
            </div>
          </form>
        </section>
      }

      <h2>Phiên bản quyển (theo băm SHA-256)</h2>
      @if (ct.phienBan.length === 0) {
        <p>SV chưa có phiên bản quyển nào.</p>
      } @else {
        <nz-table [nzShowPagination]="false" nzSize="small">
          <thead>
            <tr>
              <th>Phiên bản</th>
              <th>Loại bản</th>
              <th>Ngày nộp</th>
              <th>Băm SHA-256</th>
              <th>Bản bảo vệ</th>
            </tr>
          </thead>
          <tbody>
            @for (pb of ct.phienBan; track pb.id) {
              <tr>
                <td>{{ pb.soPhienBan }}</td>
                <td>{{ tenLoaiBan(pb.loaiBan) }}</td>
                <td>{{ pb.ngayNop | date: 'dd/MM/yyyy HH:mm' }}</td>
                <td>
                  <code class="hash">{{ pb.hashSHA256 }}</code>
                </td>
                <td>{{ pb.laBanBaoVe ? 'Có' : '—' }}</td>
              </tr>
            }
          </tbody>
        </nz-table>
      }
    }
  `,
  styles: `
    .thong-tin p,
    .khoi {
      margin: 6px 0;
    }
    .khoi {
      display: grid;
      gap: 8px;
      max-width: 640px;
    }
    .hang-nut {
      display: flex;
      gap: 8px;
    }
    .phu {
      color: rgba(0, 0, 0, 0.55);
      font-size: 12px;
    }
    .hash {
      word-break: break-all;
      font-size: 12px;
    }
  `,
})
export class LiemChinhChiTietPage implements OnInit {
  private readonly api = inject(LiemChinhService);
  private readonly destroyRef = inject(DestroyRef);

  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  protected readonly tenTrangThai = tenTrangThaiLiemChinh;
  protected readonly tenLoaiBan = tenLoaiBanQuyen;

  readonly chiTiet = signal<HoSoLiemChinhChiTietItem | null>(null);
  readonly dangLuu = signal(false);
  readonly loi = signal<string | null>(null);
  readonly dangXuLy = computed(() => this.chiTiet()?.hoSo.trangThai === 'DangXuLy');

  readonly formGhiNhan = new FormGroup({
    noiDung: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(4000)],
    }),
  });

  readonly formKetLuan = new FormGroup({
    coViPham: new FormControl<boolean>(true, {
      nonNullable: true,
      validators: [Validators.required],
    }),
    ketLuan: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(4000)],
    }),
  });

  ngOnInit(): void {
    this.tai();
  }

  tai(): void {
    this.loi.set(null);
    this.api
      .liemChinhChiTiet({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ct) => this.chiTiet.set(ct),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  ghiNhan(): void {
    if (this.formGhiNhan.invalid) {
      this.formGhiNhan.markAllAsTouched();
      return;
    }
    this.gui(() =>
      this.api.liemChinhGhiNhan({
        id: this.id(),
        body: { noiDung: this.formGhiNhan.getRawValue().noiDung.trim() },
      }),
    );
  }

  ketLuan(): void {
    if (this.formKetLuan.invalid) {
      this.formKetLuan.markAllAsTouched();
      return;
    }
    const { coViPham, ketLuan } = this.formKetLuan.getRawValue();
    this.gui(() =>
      this.api.liemChinhKetLuan({ id: this.id(), body: { coViPham, ketLuan: ketLuan.trim() } }),
    );
  }

  private gui(goi: () => Observable<HoSoLiemChinhItem>): void {
    this.loi.set(null);
    this.dangLuu.set(true);
    goi()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.tai();
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangLuu.set(false);
        },
      });
  }
}
