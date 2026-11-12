import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzSwitchModule } from 'ng-zorro-antd/switch';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import { PhongBaoVeItem, PhongBaoVeRequest } from '../../api/models';
import { PhongBaoVeService } from '../../api/services';
import { AuthService } from '../../core/auth/auth.service';

/**
 * Danh mục phòng bảo vệ theo cơ sở (Phần 11 P5/11.6). Lọc theo cơ sở đang chọn; ngừng sử dụng bằng cờ
 * ConSuDung (không xóa, vì lịch đã tham chiếu phòng).
 */
@Component({
  selector: 'app-phong-bao-ve-page',
  standalone: true,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    NzButtonModule,
    NzDrawerModule,
    NzFormModule,
    NzInputModule,
    NzInputNumberModule,
    NzSelectModule,
    NzSwitchModule,
    NzTableModule,
    NzTagModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="page-head">
      <h1>Phòng bảo vệ</h1>
      <nz-select
        [ngModel]="coSoId()"
        (ngModelChange)="doiCoSo($event)"
        nzPlaceHolder="Chọn cơ sở"
        aria-label="Cơ sở"
        style="min-width: 200px"
      >
        @for (cs of coSoList(); track cs.id) {
          <nz-option [nzValue]="cs.id" [nzLabel]="cs.tenCoSo" />
        }
      </nz-select>
      <button nz-button nzType="primary" [disabled]="coSoId() === null" (click)="moForm(null)">Thêm phòng</button>
    </section>

    <nz-table
      #bang
      [nzData]="rows()"
      [nzLoading]="dangTai()"
      [nzShowPagination]="false"
      nzSize="middle"
      nzTableLayout="fixed"
    >
      <thead>
        <tr>
          <th>Tên phòng</th>
          <th nzWidth="140px">Sức chứa</th>
          <th nzWidth="160px">Trạng thái</th>
          <th nzWidth="200px">Thao tác</th>
        </tr>
      </thead>
      <tbody>
        @for (p of bang.data; track p.id) {
          <tr>
            <td>{{ p.tenPhong }}</td>
            <td>{{ p.sucChua }}</td>
            <td>
              @if (p.conSuDung) {
                <nz-tag nzColor="green">Đang sử dụng</nz-tag>
              } @else {
                <nz-tag>Ngừng sử dụng</nz-tag>
              }
            </td>
            <td>
              <button nz-button nzType="link" (click)="moForm(p)">Sửa</button>
              @if (p.conSuDung) {
                <button nz-button nzType="link" nzDanger (click)="ngungSuDung(p)">Ngừng sử dụng</button>
              }
            </td>
          </tr>
        } @empty {
          <tr>
            <td colspan="4">{{ coSoId() === null ? 'Chọn cơ sở để xem danh mục.' : 'Chưa có phòng bảo vệ.' }}</td>
          </tr>
        }
      </tbody>
    </nz-table>

    <nz-drawer
      [nzVisible]="drawerMo()"
      [nzTitle]="editing() ? 'Sửa phòng bảo vệ' : 'Thêm phòng bảo vệ'"
      [nzWidth]="420"
      (nzOnClose)="dongForm()"
    >
      <ng-container *nzDrawerContent>
        <form nz-form [formGroup]="form" (ngSubmit)="luu()">
          <nz-form-item>
            <nz-form-label nzRequired>Tên phòng</nz-form-label>
            <nz-form-control nzErrorTip="Nhập tên phòng (tối đa 100 ký tự).">
              <input nz-input formControlName="tenPhong" maxlength="100" />
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Sức chứa</nz-form-label>
            <nz-form-control nzErrorTip="Sức chứa phải từ 1 trở lên.">
              <nz-input-number formControlName="sucChua" [nzMin]="1" [nzStep]="1" [nzPrecision]="0" />
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label>Đang sử dụng</nz-form-label>
            <nz-form-control>
              <nz-switch formControlName="conSuDung" />
            </nz-form-control>
          </nz-form-item>
          <div class="form-actions">
            <button nz-button type="button" (click)="dongForm()">Hủy</button>
            <button nz-button nzType="primary" type="submit" [disabled]="form.invalid || dangLuu()">Lưu</button>
          </div>
        </form>
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .page-head {
        display: flex;
        gap: 12px;
        align-items: center;
        margin-bottom: 16px;
        flex-wrap: wrap;
      }
      .page-head h1 {
        margin: 0 auto 0 0;
        font-size: 20px;
      }
      .form-actions {
        display: flex;
        justify-content: flex-end;
        gap: 8px;
      }
    `,
  ],
})
export class PhongBaoVePage {
  private readonly api = inject(PhongBaoVeService);
  private readonly auth = inject(AuthService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly coSoList = this.auth.coSoDuocPhep;
  readonly coSoId = signal<number | null>(this.auth.coSoDangLamViec()?.id ?? null);
  readonly rows = signal<PhongBaoVeItem[]>([]);
  readonly dangTai = signal(false);
  readonly dangLuu = signal(false);
  readonly drawerMo = signal(false);
  readonly dangSua = signal<PhongBaoVeItem | null>(null);
  readonly editing = computed(() => this.dangSua() !== null);

  readonly form = this.fb.group({
    tenPhong: this.fb.control('', [Validators.required, Validators.maxLength(100)]),
    sucChua: this.fb.control(1, [Validators.required, Validators.min(1)]),
    conSuDung: this.fb.control(true),
  });

  constructor() {
    if (this.coSoId() !== null) this.tai();
  }

  doiCoSo(id: number | null): void {
    this.coSoId.set(id);
    this.tai();
  }

  moForm(p: PhongBaoVeItem | null): void {
    this.dangSua.set(p);
    this.form.reset({
      tenPhong: p?.tenPhong ?? '',
      sucChua: p?.sucChua ?? 1,
      conSuDung: p?.conSuDung ?? true,
    });
    this.drawerMo.set(true);
  }

  dongForm(): void {
    this.drawerMo.set(false);
  }

  luu(): void {
    if (this.form.invalid) return;
    const coSo = this.coSoId();
    if (coSo === null) return;
    const v = this.form.getRawValue();
    const body: PhongBaoVeRequest = { coSoId: this.dangSua()?.coSoId ?? coSo, tenPhong: v.tenPhong.trim(), sucChua: v.sucChua, conSuDung: v.conSuDung };
    const cu = this.dangSua();
    const goi = cu ? this.api.phongBaoVeCapNhat({ id: cu.id, body }) : this.api.phongBaoVeTao({ body });
    this.dangLuu.set(true);
    goi.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.dangLuu.set(false);
        this.drawerMo.set(false);
        this.message.success('Đã lưu phòng bảo vệ.');
        this.tai();
      },
      error: () => this.dangLuu.set(false),
    });
  }

  ngungSuDung(p: PhongBaoVeItem): void {
    this.api
      .phongBaoVeCapNhat({ id: p.id, body: { coSoId: p.coSoId, tenPhong: p.tenPhong, sucChua: p.sucChua, conSuDung: false } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.message.success(`Đã ngừng sử dụng ${p.tenPhong}.`);
        this.tai();
      });
  }

  private tai(): void {
    const coSo = this.coSoId();
    if (coSo === null) {
      this.rows.set([]);
      return;
    }
    this.dangTai.set(true);
    this.api
      .phongBaoVeDanhSach({ coSoId: coSo })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.rows.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
