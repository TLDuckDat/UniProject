import { HttpContext, HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  effect,
  inject,
  model,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzSpinModule } from 'ng-zorro-antd/spin';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { Subject, catchError, debounceTime, map, of, switchMap } from 'rxjs';

import type { ChuyenVaiTroUngVienItem } from '../../api/models/chuyen-vai-tro-ung-vien-item';
import { ChuyenVaiTroService } from '../../api/services/chuyen-vai-tro.service';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { DUNG_TOKEN } from '../auth/auth-context';
import { AuthService } from '../auth/auth.service';
import { moTaPhamVi, VAI_TRO_KIEM_THU } from '../auth/vai-tro-kiem-thu';
import { SKIP_ERROR_MESSAGE } from '../http/problem-details.interceptor';
import { toVietnameseMessage } from '../http/problem-details';

/** Tài khoản đã đóng vai gần đây (localStorage: chỉ là tiện ích giao diện của người xem, không nhạy cảm). */
export const GAN_DAY_KEY = 'upm.doiVai.ganDay';
const SO_GAN_DAY = 6;

export function docGanDay(): ChuyenVaiTroUngVienItem[] {
  try {
    const v: unknown = JSON.parse(localStorage.getItem(GAN_DAY_KEY) ?? '[]');
    return Array.isArray(v)
      ? (v as ChuyenVaiTroUngVienItem[]).filter(
          (x) => typeof x?.taiKhoanId === 'number' && typeof x?.tenDangNhap === 'string',
        )
      : [];
  } catch {
    return [];
  }
}

/** Đưa tài khoản lên đầu danh sách gần đây (không trùng, tối đa 6). */
export function themGanDay(
  ds: readonly ChuyenVaiTroUngVienItem[],
  u: ChuyenVaiTroUngVienItem,
): ChuyenVaiTroUngVienItem[] {
  return [u, ...ds.filter((x) => x.taiKhoanId !== u.taiKhoanId)].slice(0, SO_GAN_DAY);
}

interface Dong {
  u: ChuyenVaiTroUngVienItem;
  /** Tiêu đề nhóm hiện phía trên dòng đầu tiên của nhóm. */
  nhom: 'Gần đây' | 'Tài khoản';
}

/**
 * Hộp «Đổi vai» mở từ mọi trang (nút trên thanh đầu trang hoặc Ctrl+K): tìm tài khoản, lọc theo vai trò, chọn bằng bàn phím.
 * Đang đóng vai vẫn tra được (dùng token Quản trị gốc) và đổi thẳng sang tài khoản khác – AuthService kết thúc vai cũ trước.
 */
@Component({
  selector: 'app-doi-vai-dialog',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    NzButtonModule,
    NzInputModule,
    NzModalModule,
    NzSpinModule,
    NzTagModule,
    SvgIconComponent,
  ],
  template: `
    <nz-modal
      [nzVisible]="mo()"
      nzTitle="Đổi vai để kiểm thử"
      [nzFooter]="chan"
      [nzWidth]="640"
      [nzAutofocus]="null"
      (nzOnCancel)="dongHop()"
      (nzAfterOpen)="oTim()?.nativeElement?.focus()"
    >
      <ng-container *nzModalContent>
        <nz-input-group [nzPrefix]="kinhLup" nzSize="large">
          <input
            #oTim
            nz-input
            aria-label="Tìm tài khoản để đóng vai"
            placeholder="Gõ tên đăng nhập hoặc họ tên (vd. pdt, gv001, sv.65…)"
            autocomplete="off"
            role="combobox"
            aria-controls="doi-vai-ds"
            [attr.aria-expanded]="dong().length > 0"
            [attr.aria-activedescendant]="dong().length > 0 ? 'doi-vai-' + chiSo() : null"
            [value]="tuKhoa()"
            (input)="goTuKhoa($any($event.target).value)"
            (keydown)="phim($event)"
          />
        </nz-input-group>
        <ng-template #kinhLup><app-svg-icon name="tim-kiem" /></ng-template>

        <div class="loc" role="group" aria-label="Lọc theo vai trò">
          <nz-tag nzMode="checkable" [nzChecked]="!vaiTro()" (nzCheckedChange)="chonVaiTro(null)"
            >Tất cả</nz-tag
          >
          @for (v of dsVaiTro; track v.ma) {
            <nz-tag
              nzMode="checkable"
              [nzChecked]="vaiTro() === v.ma"
              (nzCheckedChange)="chonVaiTro(v.ma)"
              >{{ v.ten }}</nz-tag
            >
          }
        </div>

        @if (loi(); as l) {
          <p class="loi" role="alert">{{ l }}</p>
        }

        <nz-spin [nzSpinning]="dangTai()">
          <ul id="doi-vai-ds" class="ds" role="listbox" aria-label="Tài khoản">
            @for (d of dong(); track d.nhom + d.u.taiKhoanId; let i = $index) {
              @if (i === 0 || dong()[i - 1].nhom !== d.nhom) {
                <li class="nhom" role="presentation">{{ d.nhom }}</li>
              }
              <li
                role="option"
                tabindex="-1"
                [id]="'doi-vai-' + i"
                class="dong"
                [class.chon]="i === chiSo()"
                [class.hien-tai]="d.u.taiKhoanId === dangDongVaiId()"
                [attr.aria-selected]="i === chiSo()"
                [attr.aria-disabled]="d.u.taiKhoanId === dangDongVaiId()"
                (mousemove)="chiSo.set(i)"
                (click)="dongVai(d.u)"
                (keydown.enter)="dongVai(d.u)"
              >
                <span class="tk">{{ d.u.tenDangNhap }}</span>
                <span class="ten">{{ d.u.hoTen ?? '' }}</span>
                <span class="vai">
                  @if (d.u.taiKhoanId === dangDongVaiId()) {
                    <nz-tag nzColor="orange">Đang đóng vai</nz-tag>
                  }
                  @for (p of d.u.vaiTro; track $index) {
                    <nz-tag>{{ moTa(p) }}</nz-tag>
                  }
                </span>
                @if (dangChuyen() === d.u.taiKhoanId) {
                  <app-svg-icon name="dang-tai" [spin]="true" />
                }
              </li>
            } @empty {
              @if (!dangTai()) {
                <li class="trong">Không có tài khoản phù hợp.</li>
              }
            }
          </ul>
        </nz-spin>
      </ng-container>
    </nz-modal>

    <ng-template #chan>
      <div class="chan">
        <span class="goi-y"
          ><kbd>↑</kbd><kbd>↓</kbd> chọn · <kbd>Enter</kbd> đóng vai · <kbd>Esc</kbd> đóng</span
        >
        @if (dangDongVaiId() !== null) {
          <button nz-button (click)="quayVe()">
            <app-svg-icon name="quay-ve" /> Quay về Quản trị
          </button>
        }
      </div>
    </ng-template>
  `,
  styles: `
    .loc {
      display: flex;
      flex-wrap: wrap;
      gap: 6px 0;
      margin: 12px 0;
    }
    .loi {
      color: #cf1322;
      margin: 0 0 8px;
    }
    .ds {
      list-style: none;
      margin: 0;
      padding: 0;
      max-height: min(52vh, 420px);
      overflow-y: auto;
    }
    .nhom {
      padding: 8px 8px 4px;
      font-size: 12px;
      font-weight: 600;
      color: var(--upm-muted);
      text-transform: uppercase;
      letter-spacing: 0.04em;
    }
    .dong {
      display: grid;
      grid-template-columns: minmax(110px, auto) 1fr auto;
      grid-template-areas: 'tk ten icon' 'vai vai vai';
      align-items: center;
      gap: 2px 12px;
      padding: 8px 10px;
      border-radius: 8px;
      cursor: pointer;
    }
    .dong.chon {
      background: var(--upm-sunset-wash);
      box-shadow: inset 3px 0 0 var(--upm-sunset);
    }
    .dong.hien-tai {
      cursor: default;
      opacity: 0.75;
    }
    .tk {
      grid-area: tk;
      font-family: ui-monospace, SFMono-Regular, Consolas, monospace;
      font-weight: 600;
      color: var(--upm-ink);
    }
    .ten {
      grid-area: ten;
      color: var(--upm-muted);
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }
    .vai {
      grid-area: vai;
    }
    .vai nz-tag {
      margin-top: 2px;
      font-size: 11px;
    }
    .trong {
      padding: 16px 8px;
      color: var(--upm-muted);
    }
    .chan {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      flex-wrap: wrap;
    }
    .goi-y {
      font-size: 12px;
      color: var(--upm-muted);
    }
    kbd {
      display: inline-block;
      min-width: 20px;
      margin: 0 2px;
      padding: 0 4px;
      border: 1px solid var(--upm-border);
      border-bottom-width: 2px;
      border-radius: 4px;
      font:
        11px/16px ui-monospace,
        SFMono-Regular,
        Consolas,
        monospace;
      text-align: center;
      background: var(--upm-surface);
    }
  `,
})
export class DoiVaiDialog {
  private readonly api = inject(ChuyenVaiTroService);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  /** Hộp đang mở (hai chiều với component cha). */
  readonly mo = model(false);
  /** Đã đóng vai xong tài khoản này. */
  readonly daChuyen = output<ChuyenVaiTroUngVienItem>();
  /** Đã quay về Quản trị từ hộp này. */
  readonly daQuayVe = output<void>();

  protected readonly dsVaiTro = VAI_TRO_KIEM_THU;
  protected readonly moTa = moTaPhamVi;
  protected readonly oTim = viewChild<ElementRef<HTMLInputElement>>('oTim');

  protected readonly tuKhoa = signal('');
  protected readonly vaiTro = signal<string | null>(null);
  protected readonly ketQua = signal<ChuyenVaiTroUngVienItem[]>([]);
  protected readonly ganDay = signal<ChuyenVaiTroUngVienItem[]>(docGanDay());
  protected readonly dangTai = signal(false);
  protected readonly dangChuyen = signal<number | null>(null);
  protected readonly loi = signal<string | null>(null);
  protected readonly chiSo = signal(0);
  protected readonly dangDongVaiId = computed(() => this.auth.dongVai()?.taiKhoanId ?? null);

  /** Chưa gõ/lọc gì → «Gần đây» trước, rồi danh sách tài khoản (bỏ dòng đã có trong «Gần đây»). */
  protected readonly dong = computed<Dong[]>(() => {
    const coLoc = this.tuKhoa().trim() !== '' || this.vaiTro() !== null;
    const ganDay = coLoc ? [] : this.ganDay();
    const daCo = new Set(ganDay.map((u) => u.taiKhoanId));
    return [
      ...ganDay.map((u) => ({ u, nhom: 'Gần đây' as const })),
      ...this.ketQua()
        .filter((u) => !daCo.has(u.taiKhoanId))
        .map((u) => ({ u, nhom: 'Tài khoản' as const })),
    ];
  });

  private readonly tai$ = new Subject<{ cho: boolean }>();

  constructor() {
    this.tai$
      .pipe(
        // Gõ phím: chờ 250 ms; mở hộp / chọn vai trò: tải ngay.
        switchMap(({ cho }) => (cho ? of(null).pipe(debounceTime(250)) : of(null))),
        switchMap(() => {
          this.dangTai.set(true);
          this.loi.set(null);
          return this.auth.layTokenQuanTri().pipe(
            switchMap((token) => {
              let context = new HttpContext().set(SKIP_ERROR_MESSAGE, true);
              if (token) context = context.set(DUNG_TOKEN, token);
              return this.api.chuyenVaiTroUngVien(
                { vaiTro: this.vaiTro() ?? undefined, q: this.tuKhoa().trim() || undefined },
                context,
              );
            }),
            map((ds) => ({ ds, loi: null as string | null })),
            catchError((e: unknown) => of({ ds: [], loi: thongBao(e) })),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe(({ ds, loi }) => {
        this.ketQua.set(ds);
        this.loi.set(loi);
        this.dangTai.set(false);
        this.chiSo.set(this.chiSoDauTien());
      });

    // Mỗi lần mở: làm mới danh sách gần đây và tải lại kết quả theo bộ lọc đang chọn.
    effect(() => {
      if (!this.mo()) return;
      untracked(() => {
        this.ganDay.set(docGanDay());
        this.chiSo.set(this.chiSoDauTien());
        this.tai$.next({ cho: false });
      });
    });
  }

  protected goTuKhoa(v: string): void {
    this.tuKhoa.set(v);
    this.chiSo.set(0);
    this.tai$.next({ cho: true });
  }

  protected chonVaiTro(ma: string | null): void {
    this.vaiTro.set(this.vaiTro() === ma ? null : ma);
    this.chiSo.set(0);
    this.tai$.next({ cho: false });
    this.oTim()?.nativeElement.focus();
  }

  protected phim(e: KeyboardEvent): void {
    const n = this.dong().length;
    if (e.key === 'ArrowDown' && n > 0) {
      e.preventDefault();
      this.chiSo.set((this.chiSo() + 1) % n);
      this.cuonToiDongChon();
    } else if (e.key === 'ArrowUp' && n > 0) {
      e.preventDefault();
      this.chiSo.set((this.chiSo() - 1 + n) % n);
      this.cuonToiDongChon();
    } else if (e.key === 'Enter') {
      e.preventDefault();
      const d = this.dong()[this.chiSo()];
      if (d) this.dongVai(d.u);
    }
  }

  protected dongVai(u: ChuyenVaiTroUngVienItem): void {
    if (this.dangChuyen() !== null || u.taiKhoanId === this.dangDongVaiId()) return;
    this.dangChuyen.set(u.taiKhoanId);
    this.loi.set(null);
    this.auth
      .batDauDongVai(u.taiKhoanId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangChuyen.set(null);
          const ds = themGanDay(this.ganDay(), u);
          this.ganDay.set(ds);
          try {
            localStorage.setItem(GAN_DAY_KEY, JSON.stringify(ds));
          } catch {
            // trình duyệt chặn storage – chỉ mất danh sách gần đây
          }
          this.mo.set(false);
          this.daChuyen.emit(u);
        },
        error: (e: unknown) => {
          this.dangChuyen.set(null);
          this.loi.set(thongBao(e));
        },
      });
  }

  protected quayVe(): void {
    this.mo.set(false);
    this.daQuayVe.emit();
  }

  protected dongHop(): void {
    this.mo.set(false);
  }

  /** Dòng chọn sẵn: bỏ qua tài khoản đang đóng vai (Enter ngay sẽ đổi sang tài khoản khác). */
  private chiSoDauTien(): number {
    const i = this.dong().findIndex((d) => d.u.taiKhoanId !== this.dangDongVaiId());
    return Math.max(i, 0);
  }

  private cuonToiDongChon(): void {
    queueMicrotask(() =>
      this.oTim()
        ?.nativeElement.closest('.ant-modal-body')
        ?.querySelector('.dong.chon')
        ?.scrollIntoView?.({ block: 'nearest' }),
    );
  }
}

function thongBao(e: unknown): string {
  return e instanceof HttpErrorResponse
    ? toVietnameseMessage(e)
    : 'Không thực hiện được. Thử lại sau.';
}
