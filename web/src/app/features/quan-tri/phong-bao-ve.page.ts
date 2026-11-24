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
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzSwitchModule } from 'ng-zorro-antd/switch';

import { PhongBaoVeItem, PhongBaoVeRequest } from '../../api/models';
import { PhongBaoVeService } from '../../api/services';
import {
  BangServerComponent,
  CotBang,
  ThaoTacBang,
  TruyVanBang,
} from '../../shared/components/bang-server/bang-server.component';
import { AuthService } from '../../core/auth/auth.service';

const COT: CotBang[] = [
  { key: 'tenPhong', label: 'Tên phòng', sortable: true },
  { key: 'sucChua', label: 'Sức chứa', sortable: true },
  { key: 'trangThai', label: 'Trạng thái' },
];

const THAO_TAC: ThaoTacBang[] = [
  {
    ma: 'ngung',
    nhan: 'Ngừng sử dụng',
    nguyHiem: true,
    khi: (row) => row['conSuDung'] === true,
  },
];

/**
 * Danh mục phòng bảo vệ theo cơ sở. Bảng dùng component chung `bang-server` (lọc, sắp xếp, phân trang phía
 * client vì API trả toàn bộ phòng của cơ sở). Không có Xóa: ngừng sử dụng bằng ConSuDung = false, vì lịch đã
 * tham chiếu phòng.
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
    BangServerComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="page-head">
      <h1>Phòng bảo vệ</h1>
      @if (coSoList().length > 1) {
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
      }
      <button nz-button nzType="primary" [disabled]="coSoId() === null" (click)="moForm(null)">
        Thêm phòng
      </button>
    </section>

    @if (coSoId() === null) {
      <p class="hint">Chọn cơ sở để xem danh mục phòng bảo vệ.</p>
    } @else {
      <app-bang-server
        [columns]="cot"
        [rows]="rowsHienThi()"
        [total]="tong()"
        [page]="truyVan().page"
        [pageSize]="truyVan().pageSize"
        [loading]="dangTai()"
        [coXoa]="false"
        [thaoTacKhac]="thaoTac"
        (truyVan)="capNhatTruyVan($event)"
        (suaBanGhi)="suaTuBang($event)"
        (chonThaoTac)="thaoTacTuBang($event)"
      />
    }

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
              <nz-input-number
                formControlName="sucChua"
                [nzMin]="1"
                [nzStep]="1"
                [nzPrecision]="0"
              />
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
            <button nz-button nzType="primary" type="submit" [disabled]="form.invalid || dangLuu()">
              Lưu
            </button>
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
      .hint {
        color: rgba(0, 0, 0, 0.45);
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

  readonly cot = COT;
  readonly thaoTac = THAO_TAC;
  readonly coSoList = this.auth.coSoDuocPhep;
  readonly coSoId = signal<number | null>(this.auth.coSoDangLamViec()?.id ?? null);
  readonly phong = signal<PhongBaoVeItem[]>([]);
  readonly dangTai = signal(false);
  readonly dangLuu = signal(false);
  readonly drawerMo = signal(false);
  readonly dangSua = signal<PhongBaoVeItem | null>(null);
  readonly editing = computed(() => this.dangSua() !== null);
  readonly truyVan = signal<TruyVanBang>({ page: 1, pageSize: 20, desc: false, q: '' });

  /** Lọc theo ô tìm kiếm rồi sắp xếp; API không phân trang nên phân trang ở đây. */
  private readonly daLoc = computed(() => {
    const { q, sort, desc } = this.truyVan();
    const tuKhoa = q.trim().toLowerCase();
    let ds = this.phong().filter((p) => tuKhoa === '' || p.tenPhong.toLowerCase().includes(tuKhoa));
    if (sort === 'tenPhong' || sort === 'sucChua') {
      const key = sort;
      ds = [...ds].sort((a, b) => {
        const kq =
          key === 'tenPhong' ? a.tenPhong.localeCompare(b.tenPhong, 'vi') : a.sucChua - b.sucChua;
        return desc ? -kq : kq;
      });
    }
    return ds;
  });

  readonly tong = computed(() => this.daLoc().length);

  readonly rowsHienThi = computed<Record<string, unknown>[]>(() => {
    const { page, pageSize } = this.truyVan();
    return this.daLoc()
      .slice((page - 1) * pageSize, page * pageSize)
      .map((p) => ({
        id: p.id,
        tenPhong: p.tenPhong,
        sucChua: p.sucChua,
        trangThai: p.conSuDung ? 'Đang sử dụng' : 'Ngừng sử dụng',
        conSuDung: p.conSuDung,
      }));
  });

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
    this.truyVan.set({ page: 1, pageSize: this.truyVan().pageSize, desc: false, q: '' });
    this.tai();
  }

  capNhatTruyVan(q: TruyVanBang): void {
    this.truyVan.set(q);
  }

  suaTuBang(row: Record<string, unknown>): void {
    const p = this.timPhong(row);
    if (p) this.moForm(p);
  }

  thaoTacTuBang(e: { ma: string; row: Record<string, unknown> }): void {
    const p = this.timPhong(e.row);
    if (!p) return;
    if (e.ma === 'ngung') this.ngungSuDung(p);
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
    const cu = this.dangSua();
    const body: PhongBaoVeRequest = {
      coSoId: cu?.coSoId ?? coSo,
      tenPhong: v.tenPhong.trim(),
      sucChua: v.sucChua,
      conSuDung: v.conSuDung,
    };
    const goi = cu
      ? this.api.phongBaoVeCapNhat({ id: cu.id, body })
      : this.api.phongBaoVeTao({ body });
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
      .phongBaoVeCapNhat({
        id: p.id,
        body: { coSoId: p.coSoId, tenPhong: p.tenPhong, sucChua: p.sucChua, conSuDung: false },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.message.success(`Đã ngừng sử dụng ${p.tenPhong}.`);
        this.tai();
      });
  }

  private timPhong(row: Record<string, unknown>): PhongBaoVeItem | undefined {
    return this.phong().find((p) => p.id === row['id']);
  }

  private tai(): void {
    const coSo = this.coSoId();
    if (coSo === null) {
      this.phong.set([]);
      return;
    }
    this.dangTai.set(true);
    this.api
      .phongBaoVeDanhSach({ coSoId: coSo })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.phong.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
