import { CdkDrag, CdkDragDrop, CdkDropList, DragDropModule } from '@angular/cdk/drag-drop';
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
import {
  FormArray,
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { catchError, of } from 'rxjs';

import type { CaBaoVeItem } from '../../api/models/ca-bao-ve-item';
import type { SvChoXepLichItem } from '../../api/models/sv-cho-xep-lich-item';
import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import type { PhongBaoVeItem } from '../../api/models/phong-bao-ve-item';
import type { SuatLichRequest } from '../../api/models/suat-lich-request';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { PhongBaoVeService } from '../../api/services/phong-bao-ve.service';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';
import { thongBaoLoi } from './hoi-dong.page';
import { LichBaoVeTaiService } from './lich-bao-ve-tai.service';

/** Một suất lịch (đã xếp hoặc đang xếp thử). */
export interface Suat {
  /** Id lịch đã lưu (chỉ với suất đã lưu, để dời buổi). */
  lichId?: number;
  ngayBaoVe: string;
  ca: number;
  phongBaoVeId: number;
  hoiDongId: number;
  svTrongDotId: number;
  maSV: string;
  hoTen: string;
  maHD: string;
  moi: boolean;
}

/**
 * Kiểm xung đột trực quan (E05 theo phía client): cùng ngày + ca thì không trùng phòng, không dùng 2 phòng,
 * không trùng giảng viên giữa các HĐ. Server kiểm lại khi lưu và là nguồn chuẩn.
 */
export function xungDot(s: Suat, tatCa: Suat[], gvCuaHd: Record<number, number[]>): string | null {
  for (const o of tatCa) {
    if (o === s || o.ngayBaoVe !== s.ngayBaoVe || o.ca !== s.ca) continue;
    if (o.phongBaoVeId === s.phongBaoVeId && o.hoiDongId !== s.hoiDongId)
      return 'Phòng đã có Hội đồng khác trong ca này';
    if (o.hoiDongId === s.hoiDongId && o.phongBaoVeId !== s.phongBaoVeId)
      return 'Hội đồng này đã dùng phòng khác trong ca này';
    if (o.hoiDongId !== s.hoiDongId) {
      const trung = (gvCuaHd[s.hoiDongId] ?? []).some((g) =>
        (gvCuaHd[o.hoiDongId] ?? []).includes(g),
      );
      if (trung) return 'Có giảng viên trùng lịch với Hội đồng khác trong ca này';
    }
  }
  return null;
}

/** Từ suất gợi ý (LichBaoVeItem) sang suất đang xếp thử. */
export function suatTuGoiY(l: LichBaoVeItem): Suat {
  return {
    ngayBaoVe: l.ngayBaoVe,
    ca: l.ca,
    phongBaoVeId: l.phongBaoVeId,
    hoiDongId: l.hoiDongId,
    svTrongDotId: l.svTrongDotId,
    maSV: l.maSV,
    hoTen: l.hoTen,
    maHD: l.maHD,
    moi: true,
  };
}

/** Một dòng cấu hình giờ của ca (Typed Reactive Forms). */
type CaFormGroup = FormGroup<{
  ca: FormControl<number>;
  gioBatDau: FormControl<string>;
  gioKetThuc: FormControl<string>;
}>;

function taoDongCa(ca: number, gioBatDau: string, gioKetThuc: string): CaFormGroup {
  return new FormGroup({
    ca: new FormControl(ca, { nonNullable: true }),
    gioBatDau: new FormControl(gioBatDau, { nonNullable: true, validators: [Validators.required] }),
    gioKetThuc: new FormControl(gioKetThuc, {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });
}

/** "07:30:00" (server) → "07:30" (ô nhập, hiển thị). */
export function hhmm(gio: string): string {
  return gio.slice(0, 5);
}

/** "07:30" (ô nhập) → "07:30:00" (TimeOnly phía server). */
export function giayHhmmss(gio: string): string {
  return gio.length === 5 ? `${gio}:00` : gio;
}

/**
 * Xếp lịch bảo vệ (Giáo vụ): lưới ngày × ca × phòng. Kéo SV DUOC_BAO_VE từ danh sách chờ vào ô (CDK drag-drop),
 * hoặc "Gợi ý xếp" rồi xác nhận đưa vào lưới. Suất mới chỉ lưu khi bấm "Lưu lịch".
 */
@Component({
  selector: 'app-xep-lich-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CdkDrag,
    CdkDropList,
    DragDropModule,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzDrawerModule,
    NzInputNumberModule,
    NzSelectModule,
    HuongDanNoteComponent,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Xếp lịch bảo vệ</nz-breadcrumb-item>
    </nz-breadcrumb>

    <section class="head">
      <h1>Xếp lịch bảo vệ</h1>
      <div class="ctrl">
        <label
          >Ngày <input type="date" [ngModel]="ngay()" (ngModelChange)="ngay.set($event)"
        /></label>
        <label
          >Số ca/ngày
          <nz-input-number
            [ngModel]="soCa()"
            (ngModelChange)="soCa.set($event ?? 1)"
            [nzMin]="1"
            [nzMax]="6"
            [nzPrecision]="0"
        /></label>
        <nz-select
          [ngModel]="hdXep()"
          (ngModelChange)="hdXep.set($event)"
          nzPlaceHolder="Hội đồng đang xếp"
          style="min-width: 220px"
        >
          @for (h of dsHd(); track h.id) {
            <nz-option [nzValue]="h.id" [nzLabel]="h.maHD + ' – ' + h.tenHD" />
          }
        </nz-select>
        <button nz-button (click)="moGoiY()">Gợi ý xếp</button>
        <button nz-button (click)="moDrawerCa()">Giờ các ca</button>
        <a nz-button [routerLink]="['/dot-datn', id(), 'phien-bao-ve']">Phiên bảo vệ</a>
        <button
          nz-button
          nzType="primary"
          [disabled]="thuXep().length === 0 || dangLuu()"
          (click)="luu()"
        >
          Lưu lịch ({{ thuXep().length }} suất mới)
        </button>
      </div>
    </section>

    <app-huong-dan-note muc="xep-lich" />

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }
    @if (xungDotThu().length > 0) {
      <nz-alert
        nzType="warning"
        nzShowIcon
        [nzMessage]="'Có ' + xungDotThu().length + ' suất xung đột – sửa trước khi lưu'"
      />
    }

    <div class="bo-cuc">
      <aside class="cho">
        <h3>SV chờ xếp ({{ choXep().length }})</h3>
        <div cdkDropList id="cho" class="danh-sach" [cdkDropListConnectedTo]="idsO()">
          @for (sv of choXep(); track sv.id) {
            <div cdkDrag [cdkDragData]="sv" class="sv">{{ sv.maSV }} – {{ sv.hoTen }}</div>
          } @empty {
            <p class="hint">Không còn SV chờ xếp.</p>
          }
        </div>
      </aside>

      <section class="luoi-wrap">
        <table class="luoi">
          <thead>
            <tr>
              <th>Ca</th>
              @for (p of dsPhong(); track p.id) {
                <th>{{ p.tenPhong }}</th>
              }
            </tr>
          </thead>
          <tbody>
            @for (ca of caList(); track ca) {
              <tr>
                <th>
                  Ca {{ ca }}
                  @if (gioCa(ca); as gio) {
                    <br /><small class="gio">{{ gio }}</small>
                  }
                </th>
                @for (p of dsPhong(); track p.id) {
                  <td>
                    <div
                      cdkDropList
                      [id]="ido(ca, p.id)"
                      class="o"
                      (cdkDropListDropped)="tha($event, ca, p.id)"
                    >
                      @for (s of oCua(ca, p.id); track s.svTrongDotId + '-' + s.moi) {
                        <div class="suat" [class.moi]="s.moi" [class.loi]="xungDotCua(s)">
                          <span>{{ s.maHD }} · {{ s.maSV }}</span>
                          @if (s.moi) {
                            <button nz-button nzType="link" nzSize="small" (click)="boSuat(s)">
                              ✕
                            </button>
                          }
                          @if (!s.moi && s.lichId) {
                            <button nz-button nzType="link" nzSize="small" (click)="moDoiLich(s)">
                              Dời
                            </button>
                          }
                          @if (xungDotCua(s); as m) {
                            <small class="loi-msg">{{ m }}</small>
                          }
                        </div>
                      } @empty {
                        <span class="trong">—</span>
                      }
                    </div>
                  </td>
                }
              </tr>
            }
          </tbody>
        </table>

        <div class="pdf">
          <nz-select
            [ngModel]="hdPdf()"
            (ngModelChange)="hdPdf.set($event)"
            nzPlaceHolder="Hội đồng để xuất PDF"
            [nzDropdownMatchSelectWidth]="false"
            style="min-width: 280px"
          >
            @for (h of dsHd(); track h.id) {
              <nz-option [nzValue]="h.id" [nzLabel]="h.maHD + ' – ' + h.tenHD" />
            }
          </nz-select>
          <button nz-button [disabled]="hdPdf() === null" (click)="xuatPdf()">
            Xuất PDF lịch theo HĐ
          </button>
        </div>
      </section>
    </div>

    <nz-drawer
      [nzVisible]="drawerGoiY()"
      nzTitle="Gợi ý xếp lịch (chưa lưu)"
      [nzWidth]="560"
      (nzOnClose)="drawerGoiY.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Gợi ý chỉ hiển thị. Bấm "Đưa vào lưới" để xếp thử, rồi kiểm lại và "Lưu lịch".
        </p>
        <label
          >Ngày bắt đầu
          <input
            type="date"
            [ngModel]="goiY.ngayBatDau"
            (ngModelChange)="goiY.ngayBatDau = $event" /></label
        ><br />
        <label
          >Số ngày <nz-input-number [(ngModel)]="goiY.soNgay" [nzMin]="1" [nzPrecision]="0"
        /></label>
        <label
          >Ca/ngày <nz-input-number [(ngModel)]="goiY.soCaMoiNgay" [nzMin]="1" [nzPrecision]="0"
        /></label>
        <label
          >SV/ca <nz-input-number [(ngModel)]="goiY.soSVMoiCa" [nzMin]="1" [nzPrecision]="0"
        /></label>
        <div class="chon">
          <nz-select
            [(ngModel)]="goiY.hoiDongIds"
            nzMode="multiple"
            [nzDropdownMatchSelectWidth]="false"
            nzPlaceHolder="Hội đồng"
            style="width: 100%"
          >
            @for (h of dsHd(); track h.id) {
              <nz-option [nzValue]="h.id" [nzLabel]="h.maHD + ' – ' + h.tenHD" />
            }
          </nz-select>
          <nz-select
            [(ngModel)]="goiY.phongBaoVeIds"
            nzMode="multiple"
            nzPlaceHolder="Phòng"
            style="width: 100%"
          >
            @for (p of dsPhong(); track p.id) {
              <nz-option [nzValue]="p.id" [nzLabel]="p.tenPhong" />
            }
          </nz-select>
        </div>
        <button nz-button nzType="primary" (click)="chayGoiY()">Gợi ý</button>

        @if (goiYKq(); as kq) {
          <p>Xếp được {{ kq.suats.length }} suất; chưa xếp: {{ kq.chuaXep.length }}</p>
          <ul>
            @for (s of kq.suats; track s.svTrongDotId) {
              <li>
                {{ s.ngayBaoVe }} · ca {{ s.ca }} · {{ s.tenPhong }} · {{ s.maHD }} · {{ s.maSV }}
              </li>
            }
          </ul>
          <button
            nz-button
            nzType="primary"
            (click)="dungGoiY()"
            [disabled]="kq.suats.length === 0"
          >
            Đưa vào lưới (chưa lưu)
          </button>
        }
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerCa()"
      nzTitle="Giờ các ca của đợt"
      [nzWidth]="480"
      (nzOnClose)="drawerCa.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Giờ dùng cho lưới xếp lịch và PDF. Ca đánh số từ 1; ca sau không bắt đầu trước khi ca
          trước kết thúc.
        </p>
        <form [formGroup]="formCa">
          <div formArrayName="cac">
            @for (dong of formCa.controls.cac.controls; track $index; let i = $index) {
              <div class="dong-ca" [formGroupName]="i">
                <span class="so-ca">Ca {{ dong.controls.ca.value }}</span>
                <input type="time" formControlName="gioBatDau" aria-label="Giờ bắt đầu" />
                <span>–</span>
                <input type="time" formControlName="gioKetThuc" aria-label="Giờ kết thúc" />
              </div>
            }
          </div>
        </form>
        <button nz-button nzType="primary" (click)="luuCa()">Lưu giờ các ca</button>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerDoi()"
      nzTitle="Dời buổi bảo vệ"
      [nzWidth]="420"
      (nzOnClose)="drawerDoi.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Hội đồng giữ nguyên. Hệ thống kiểm lại trùng phòng, trùng giảng viên và quy chế theo khóa
          của SV.
        </p>
        <form [formGroup]="formDoi" class="chon">
          <label>Ngày <input type="date" formControlName="ngay" /></label>
          <label>Ca <nz-input-number formControlName="ca" [nzMin]="1" [nzPrecision]="0" /></label>
          <label>
            Phòng
            <nz-select
              formControlName="phongBaoVeId"
              nzPlaceHolder="Chọn phòng"
              style="min-width: 220px"
            >
              @for (p of dsPhong(); track p.id) {
                <nz-option [nzValue]="p.id" [nzLabel]="p.tenPhong" />
              }
            </nz-select>
          </label>
        </form>
        <button nz-button nzType="primary" (click)="luuDoiLich()">Dời buổi</button>
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .head {
        display: flex;
        justify-content: space-between;
        align-items: center;
        flex-wrap: wrap;
        gap: 8px;
        margin: 12px 0;
      }
      .ctrl {
        display: flex;
        gap: 8px;
        align-items: center;
        flex-wrap: wrap;
      }
      .bo-cuc {
        display: grid;
        grid-template-columns: 240px 1fr;
        gap: 16px;
      }
      .danh-sach {
        min-height: 120px;
        border: 1px dashed #bbb;
        padding: 8px;
      }
      .sv {
        padding: 6px 8px;
        margin-bottom: 6px;
        background: #fff;
        border: 1px solid #ddd;
        cursor: grab;
      }
      .luoi {
        border-collapse: collapse;
        width: 100%;
      }
      .luoi th,
      .luoi td {
        border: 1px solid #e5e5e5;
        padding: 4px;
        vertical-align: top;
      }
      .o {
        min-height: 56px;
      }
      .suat {
        background: #f5f5f5;
        padding: 2px 4px;
        margin-bottom: 4px;
        font-size: 12px;
      }
      .suat.moi {
        background: #e6f4ff;
        border: 1px dashed var(--upm-sky-strong);
      }
      .suat.loi {
        background: #fff1f0;
        border-color: #ff4d4f;
      }
      .loi-msg {
        color: #cf1322;
        display: block;
      }
      .trong,
      .hint {
        color: rgba(0, 0, 0, 0.35);
      }
      .pdf {
        margin-top: 12px;
        display: flex;
        gap: 8px;
        align-items: center;
      }
      .chon {
        display: grid;
        gap: 8px;
        margin: 12px 0;
      }
      .gio {
        font-weight: normal;
        color: rgba(0, 0, 0, 0.65);
      }
      .dong-ca {
        display: flex;
        gap: 8px;
        align-items: center;
        margin-bottom: 8px;
      }
      .so-ca {
        min-width: 56px;
      }
    `,
  ],
})
export class XepLichPage implements OnInit {
  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  private readonly dotApi = inject(DotDatnService);
  private readonly hdApi = inject(HoiDongService);
  private readonly lichApi = inject(LichBaoVeService);
  private readonly phongApi = inject(PhongBaoVeService);
  private readonly taiPdf = inject(LichBaoVeTaiService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  readonly dsHd = signal<HoiDongItem[]>([]);
  readonly dsPhong = signal<PhongBaoVeItem[]>([]);
  readonly lichDot = signal<LichBaoVeItem[]>([]);
  readonly sinhVienDuocBaoVe = signal<SvChoXepLichItem[]>([]);
  readonly thuXep = signal<Suat[]>([]);
  readonly ngay = signal<string>(new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 10));
  readonly hdXep = signal<number | null>(null);
  readonly hdPdf = signal<number | null>(null);
  readonly loi = signal<string | null>(null);
  readonly dangLuu = signal(false);
  readonly drawerGoiY = signal(false);
  readonly goiYKq = signal<{ suats: LichBaoVeItem[]; chuaXep: string[] } | null>(null);
  readonly soCa = signal(2);
  /** Giờ các ca đã cấu hình cho đợt (rỗng nếu chưa cấu hình). */
  readonly caGio = signal<CaBaoVeItem[]>([]);
  readonly drawerCa = signal(false);
  readonly formCa = new FormGroup({ cac: new FormArray<CaFormGroup>([]) });
  /** Dời buổi đã lưu: giữ Hội đồng, đổi ngày/ca/phòng; server là nguồn chuẩn (E05, E01). */
  readonly drawerDoi = signal(false);
  readonly suatDoi = signal<Suat | null>(null);
  readonly formDoi = new FormGroup({
    ngay: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    ca: new FormControl(1, { nonNullable: true, validators: [Validators.required] }),
    phongBaoVeId: new FormControl<number | null>(null, [Validators.required]),
  });
  readonly goiY: {
    ngayBatDau: string;
    soNgay: number;
    soCaMoiNgay: number;
    soSVMoiCa: number;
    hoiDongIds: number[];
    phongBaoVeIds: number[];
  } = {
    ngayBatDau: '',
    soNgay: 3,
    soCaMoiNgay: 2,
    soSVMoiCa: 2,
    hoiDongIds: [],
    phongBaoVeIds: [],
  };

  /** Gán GV của từng HĐ (chỉ thành viên còn hiệu lực) để kiểm trùng GV. */
  readonly gvCuaHd = computed<Record<number, number[]>>(() =>
    Object.fromEntries(
      this.dsHd().map((h) => [
        h.id,
        h.thanhViens.filter((t) => t.dangHieuLuc).map((t) => t.giangVienId),
      ]),
    ),
  );

  /**
   * Số ca trên lưới: theo «Số ca/ngày» (hoặc giờ ca đã cấu hình), nhưng không ít hơn ca lớn nhất của suất đã lưu
   * hoặc đang xếp thử – nếu không, suất ở ca cao hơn bị ẩn (ví dụ demo: HĐ-B ca 3 khi đợt chưa cấu hình giờ ca).
   */
  readonly caList = computed(() => {
    const caCaoNhat = Math.max(
      0,
      ...this.lichDot().map((l) => l.ca),
      ...this.thuXep().map((s) => s.ca),
    );
    return Array.from({ length: Math.max(this.soCa(), caCaoNhat) }, (_, i) => i + 1);
  });

  /** Id các ô lưới (để danh sách chờ kéo được vào từng ô). */
  readonly idsO = computed(() =>
    this.dsPhong().flatMap((p) => this.caList().map((ca) => this.ido(ca, p.id))),
  );

  /** Lịch đã lưu + suất đang xếp thử: cùng một danh sách để kiểm xung đột. */
  private readonly tatCaSuat = computed<Suat[]>(() => [
    ...this.lichDot().map((l) => ({ ...suatTuGoiY(l), moi: false, lichId: l.id })),
    ...this.thuXep(),
  ]);

  readonly xungDotThu = computed(() =>
    this.thuXep().filter((s) => xungDot(s, this.tatCaSuat(), this.gvCuaHd()) !== null),
  );

  readonly choXep = computed(() => {
    const daXep = new Set([
      ...this.lichDot().map((l) => l.svTrongDotId),
      ...this.thuXep().map((s) => s.svTrongDotId),
    ]);
    return this.sinhVienDuocBaoVe().filter((sv) => !daXep.has(sv.id));
  });

  ngOnInit(): void {
    this.taiTatCa();
  }

  private taiTatCa(): void {
    this.hdApi
      .hoiDongDanhSach({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.dsHd.set(ds));
    this.lichApi
      .lichBaoVeDanhSach({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.lichDot.set(ds));
    this.lichApi
      .caBaoVeDanhSach({ dotId: this.id() })
      .pipe(
        catchError(() => of([] as CaBaoVeItem[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((ds) => {
        this.caGio.set(ds);
        if (ds.length > 0) this.soCa.set(ds.length);
      });
    this.dotApi
      .dotDatnLay({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((d) => {
        this.phongApi
          .phongBaoVeDanhSach({ coSoId: d.coSoId })
          .pipe(
            catchError(() => of([] as PhongBaoVeItem[])),
            takeUntilDestroyed(this.destroyRef),
          )
          .subscribe((ps) => this.dsPhong.set(ps.filter((p) => p.conSuDung)));
      });
    // SV DUOC_BAO_VE chờ xếp (mã, họ tên): endpoint riêng của lịch bảo vệ – Giáo vụ không có quyền xem danh sách hồ sơ đợt.
    this.lichApi
      .lichBaoVeSinhVienChoXep({ dotId: this.id() })
      .pipe(
        catchError(() => of([] as SvChoXepLichItem[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((ds) => this.sinhVienDuocBaoVe.set(ds));
  }

  ido(ca: number, phongId: number): string {
    return `o-${ca}-${phongId}`;
  }

  oCua(ca: number, phongId: number): Suat[] {
    const ngay = this.ngay();
    return this.tatCaSuat().filter(
      (s) => s.ngayBaoVe === ngay && s.ca === ca && s.phongBaoVeId === phongId,
    );
  }

  xungDotCua(s: Suat): string | null {
    return xungDot(s, this.tatCaSuat(), this.gvCuaHd());
  }

  /** Thả SV từ danh sách chờ vào ô (ngày đang chọn, ca, phòng). Cần chọn HĐ đang xếp trước. */
  tha(e: CdkDragDrop<unknown>, ca: number, phongId: number): void {
    const sv = e.item.data as SvChoXepLichItem | undefined;
    if (!sv) return;
    const hd = this.hdXep();
    if (hd === null) {
      this.loi.set('Chọn Hội đồng đang xếp trước khi thả SV vào lưới.');
      return;
    }
    this.loi.set(null);
    const maHD = this.dsHd().find((h) => h.id === hd)?.maHD ?? '';
    const s: Suat = {
      ngayBaoVe: this.ngay(),
      ca,
      phongBaoVeId: phongId,
      hoiDongId: hd,
      svTrongDotId: sv.id,
      maSV: sv.maSV,
      hoTen: sv.hoTen,
      maHD,
      moi: true,
    };
    this.thuXep.update((ds) => [...ds, s]);
  }

  /** Kéo ngược SV từ lưới về danh sách chờ = bỏ suất mới. */
  thaKhoiLuoi(e: CdkDragDrop<unknown>): void {
    const sv = e.item.data as SvChoXepLichItem | undefined;
    if (sv) this.thuXep.update((ds) => ds.filter((s) => s.svTrongDotId !== sv.id));
  }

  boSuat(s: Suat): void {
    this.thuXep.update((ds) => ds.filter((x) => x !== s));
  }

  moGoiY(): void {
    this.goiYKq.set(null);
    this.goiY.ngayBatDau = this.ngay();
    this.drawerGoiY.set(true);
  }

  /** Giờ hiển thị của ca (rỗng nếu chưa cấu hình). */
  gioCa(ca: number): string {
    const c = this.caGio().find((x) => x.ca === ca);
    return c ? `${hhmm(c.gioBatDau)} – ${hhmm(c.gioKetThuc)}` : '';
  }

  /** Mở hộp cấu hình giờ, một dòng cho mỗi ca đang hiển thị trên lưới. */
  moDrawerCa(): void {
    const cac = this.formCa.controls.cac;
    cac.clear();
    for (const ca of this.caList()) {
      const cu = this.caGio().find((x) => x.ca === ca);
      cac.push(taoDongCa(ca, cu ? hhmm(cu.gioBatDau) : '', cu ? hhmm(cu.gioKetThuc) : ''));
    }
    this.drawerCa.set(true);
  }

  luuCa(): void {
    if (this.formCa.invalid) {
      this.loi.set('Nhập đủ giờ bắt đầu và giờ kết thúc cho mọi ca.');
      return;
    }
    const cac: CaBaoVeItem[] = this.formCa.controls.cac.controls.map((g) => {
      const v = g.getRawValue();
      return { ca: v.ca, gioBatDau: giayHhmmss(v.gioBatDau), gioKetThuc: giayHhmmss(v.gioKetThuc) };
    });
    this.lichApi
      .caBaoVeLuu({ dotId: this.id(), body: { cac } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.caGio.set(ds);
          this.soCa.set(ds.length);
          this.loi.set(null);
          this.drawerCa.set(false);
          this.message.success('Đã lưu giờ các ca.');
        },
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  /** Mở hộp dời buổi đã lưu (điền sẵn ngày, ca, phòng hiện tại). */
  moDoiLich(s: Suat): void {
    this.suatDoi.set(s);
    this.formDoi.reset({ ngay: s.ngayBaoVe, ca: s.ca, phongBaoVeId: s.phongBaoVeId });
    this.drawerDoi.set(true);
  }

  luuDoiLich(): void {
    const s = this.suatDoi();
    if (!s?.lichId || this.formDoi.invalid) {
      this.loi.set('Chọn đủ ngày, ca và phòng để dời buổi.');
      return;
    }
    const v = this.formDoi.getRawValue();
    this.lichApi
      .lichBaoVeDoiLich({
        id: s.lichId,
        body: { ngayBaoVe: v.ngay, ca: v.ca, phongBaoVeId: v.phongBaoVeId ?? s.phongBaoVeId },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (moi) => {
          this.lichDot.update((ds) => ds.map((x) => (x.id === moi.id ? moi : x)));
          this.drawerDoi.set(false);
          this.loi.set(null);
          this.message.success('Đã dời buổi bảo vệ.');
        },
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  chayGoiY(): void {
    this.lichApi
      .lichBaoVeGoiY({
        dotId: this.id(),
        body: {
          ngayBatDau: this.goiY.ngayBatDau,
          soNgay: this.goiY.soNgay,
          soCaMoiNgay: this.goiY.soCaMoiNgay,
          soSVMoiCa: this.goiY.soSVMoiCa,
          hoiDongIds: this.goiY.hoiDongIds,
          phongBaoVeIds: this.goiY.phongBaoVeIds,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => this.goiYKq.set({ suats: kq.suats, chuaXep: kq.chuaXep }),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  /** Đưa gợi ý vào lưới như suất đang xếp thử (chưa lưu). */
  dungGoiY(): void {
    const kq = this.goiYKq();
    if (!kq) return;
    this.thuXep.update((ds) => [...ds, ...kq.suats.map(suatTuGoiY)]);
    this.drawerGoiY.set(false);
    this.message.info('Đã đưa gợi ý vào lưới. Kiểm tra xung đột rồi bấm "Lưu lịch".');
  }

  luu(): void {
    if (this.xungDotThu().length > 0) {
      this.loi.set('Còn suất xung đột. Sửa trước khi lưu.');
      return;
    }
    const suats: SuatLichRequest[] = this.thuXep().map((s, i) => ({
      ca: s.ca,
      hoiDongId: s.hoiDongId,
      ngayBaoVe: s.ngayBaoVe,
      phongBaoVeId: s.phongBaoVeId,
      svTrongDotId: s.svTrongDotId,
      thuTu: i + 1,
    }));
    this.dangLuu.set(true);
    this.lichApi
      .lichBaoVeLuu({ dotId: this.id(), body: { suats } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.dangLuu.set(false);
          this.loi.set(null);
          this.thuXep.set([]);
          this.lichDot.set(ds);
          this.message.success('Đã lưu lịch bảo vệ.');
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  xuatPdf(): void {
    const hd = this.hdPdf();
    if (hd === null) return;
    this.taiPdf
      .taiPdfHoiDong(hd)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (blob) => {
          const url = URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = `lich-bao-ve-hd-${hd}.pdf`;
          a.click();
          URL.revokeObjectURL(url);
        },
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }
}
