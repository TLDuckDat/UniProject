import { DecimalPipe } from '@angular/common';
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
import {
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzEmptyModule } from 'ng-zorro-antd/empty';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { BoMonTomTat } from '../../api/models/bo-mon-tom-tat';
import type { DangKyNguyenVongItem } from '../../api/models/dang-ky-nguyen-vong-item';
import type { DeTaiItem } from '../../api/models/de-tai-item';
import { DeTaiService } from '../../api/services/de-tai.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import {
  LOAI_DE_TAI_LUA_CHON,
  nhanLoaiDeTai,
  nhanNguyenVong,
  nhanTrangThaiDeTai,
} from './de-tai-nhan';

interface DeTaiControls {
  tenDeTai: FormControl<string>;
  moTa: FormControl<string>;
  boMonId: FormControl<number | null>;
  loaiDeTai: FormControl<string>;
  maxSV: FormControl<number>;
}

export type BoLocDeTaiGv =
  'TAT_CA' | 'SV_DE_XUAT' | 'CHO_DUYET_SV' | 'DANG_QUAN_LY' | 'CHO_BM_DUYET';

/**
 * Tab GV:
 * - Khay ưu tiên đầu trang gom cả (1) đề xuất của SV chờ GV xác nhận lẫn (2) đề tài có SV đăng ký nguyện vọng chờ duyệt.
 * - Các nút xác nhận/từ chối rõ nét, hiển thị số SV chờ duyệt trực tiếp trên dòng bảng.
 */
@Component({
  selector: 'app-tab-gv',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DecimalPipe,
    ReactiveFormsModule,
    NzAlertModule,
    NzButtonModule,
    NzDrawerModule,
    NzEmptyModule,
    NzFormModule,
    NzInputModule,
    NzInputNumberModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
  ],
  template: `
    <!-- Khay ưu tiên đầu trang: mọi mục cần Giảng viên bấm xác nhận nằm ngay đây -->
    @if (svDeXuatChoXacNhan().length > 0 || deTaiCoSvChoDuyet().length > 0) {
      <section class="upm-action-banner" aria-label="Các mục chờ giảng viên xác nhận">
        <div class="upm-action-banner-head">
          <div class="upm-action-banner-title">
            <span>Cần Giảng viên xác nhận</span>
            <nz-tag nzColor="orange">
              {{ svDeXuatChoXacNhan().length + tongSvChoDuyetNv() }} yêu cầu chờ xử lý
            </nz-tag>
          </div>
        </div>

        @if (svDeXuatChoXacNhan().length > 0) {
          <div class="nhom-uu-tien">
            <div class="tieu-de-nhom">
              1. Sinh viên tự đề xuất đề tài nhờ thầy/cô hướng dẫn ({{
                svDeXuatChoXacNhan().length
              }})
            </div>
            <div class="ds-de-xuat">
              @for (d of svDeXuatChoXacNhan(); track d.id) {
                <div class="the-de-xuat">
                  <div class="thong-tin">
                    <div class="dong-ten">
                      <nz-tag nzColor="purple">
                        SV: {{ d.maSVDeXuat }}{{ d.hoTenSVDeXuat ? ' – ' + d.hoTenSVDeXuat : '' }}
                      </nz-tag>
                      <strong>{{ d.tenDeTai }}</strong>
                      @if (d.canhBaoTrung) {
                        <nz-tag nzColor="gold">Cảnh báo trùng năm trước</nz-tag>
                      }
                    </div>
                    <div class="phu">
                      Bộ môn: {{ d.tenBoMon }} ({{ d.maBoMon }}) · Loại: {{ loai(d.loaiDeTai) }}
                      @if (d.moTa) {
                        · Mô tả: {{ d.moTa }}
                      }
                    </div>
                  </div>
                  <div class="nut-nhanh">
                    <button
                      nz-button
                      nzSize="small"
                      class="upm-btn-confirm"
                      (click)="xacNhan(d, true)"
                    >
                      Nhận hướng dẫn
                    </button>
                    <button nz-button nzDanger nzSize="small" (click)="xacNhan(d, false)">
                      Từ chối
                    </button>
                  </div>
                </div>
              }
            </div>
          </div>
        }

        @if (deTaiCoSvChoDuyet().length > 0) {
          <div class="nhom-uu-tien">
            <div class="tieu-de-nhom">
              {{ svDeXuatChoXacNhan().length > 0 ? '2.' : '1.' }} Đề tài có sinh viên đăng ký nguyện
              vọng chờ thầy/cô duyệt ({{ tongSvChoDuyetNv() }} lượt đăng ký)
            </div>
            <div class="ds-de-xuat">
              @for (d of deTaiCoSvChoDuyet(); track d.id) {
                <div class="the-de-xuat">
                  <div class="thong-tin">
                    <div class="dong-ten">
                      <nz-tag nzColor="orange">{{ d.soSVChoDuyet }} SV chờ duyệt</nz-tag>
                      <strong>{{ d.tenDeTai }}</strong>
                    </div>
                    <div class="phu">
                      Đã nhận: {{ d.soSVDaNhan }}/{{ d.maxSV }} SV · Bộ môn: {{ d.tenBoMon }}
                    </div>
                  </div>
                  <div class="nut-nhanh">
                    <button nz-button nzType="primary" nzSize="small" (click)="moDangKy(d)">
                      Mở duyệt {{ d.soSVChoDuyet }} sinh viên
                    </button>
                  </div>
                </div>
              }
            </div>
          </div>
        }
      </section>
    }

    <div class="thanh">
      <div class="bo-loc">
        <button
          nz-button
          [nzType]="boLoc() === 'TAT_CA' ? 'primary' : 'default'"
          (click)="boLoc.set('TAT_CA')"
        >
          Tất cả ({{ items().length }})
        </button>
        <button
          nz-button
          [nzType]="boLoc() === 'SV_DE_XUAT' ? 'primary' : 'default'"
          (click)="boLoc.set('SV_DE_XUAT')"
        >
          Sinh viên đề xuất ({{ svDeXuatDs().length }})
          @if (svDeXuatChoXacNhan().length > 0) {
            <nz-tag class="tag-dem" nzColor="orange"
              >{{ svDeXuatChoXacNhan().length }} chờ nhận</nz-tag
            >
          }
        </button>
        <button
          nz-button
          [nzType]="boLoc() === 'CHO_DUYET_SV' ? 'primary' : 'default'"
          (click)="boLoc.set('CHO_DUYET_SV')"
        >
          Có SV chờ duyệt NV ({{ deTaiCoSvChoDuyet().length }})
          @if (tongSvChoDuyetNv() > 0) {
            <nz-tag class="tag-dem" nzColor="orange">{{ tongSvChoDuyetNv() }} SV</nz-tag>
          }
        </button>
        <button
          nz-button
          [nzType]="boLoc() === 'DANG_QUAN_LY' ? 'primary' : 'default'"
          (click)="boLoc.set('DANG_QUAN_LY')"
        >
          Đề tài đã duyệt ({{ dangQuanLyDs().length }})
        </button>
        <button
          nz-button
          [nzType]="boLoc() === 'CHO_BM_DUYET' ? 'primary' : 'default'"
          (click)="boLoc.set('CHO_BM_DUYET')"
        >
          Chờ Bộ môn duyệt ({{ choBmDuyetDs().length }})
        </button>
      </div>
      <button nz-button nzType="primary" (click)="moForm()">+ Đề xuất đề tài mới</button>
    </div>

    <nz-table
      #bang
      nzSize="middle"
      [nzData]="danhSachLoc()"
      [nzLoading]="dangTai()"
      [nzPageSize]="15"
      [nzHideOnSinglePage]="true"
    >
      <thead>
        <tr>
          <th>Đề tài</th>
          <th>Bộ môn</th>
          <th>Loại</th>
          <th nzAlign="right">Số SV</th>
          <th>Trạng thái</th>
          <th>Thao tác xác nhận</th>
        </tr>
      </thead>
      <tbody>
        @for (d of bang.data; track d.id) {
          <tr [class.dong-can-xu-ly]="d.trangThaiDuyet === 'Nhap' || (d.soSVChoDuyet ?? 0) > 0">
            <td>
              <div class="ten-de-tai">{{ d.tenDeTai }}</div>
              @if (d.moTa) {
                <div class="phu">{{ d.moTa }}</div>
              }
              <div class="nhan-phu">
                @if (d.canhBaoTrung) {
                  <nz-tag nzColor="gold">Trùng đề tài năm trước</nz-tag>
                }
                @if (d.nguonDeXuat === 'SV') {
                  <nz-tag nzColor="purple">
                    SV đề xuất: {{ d.maSVDeXuat
                    }}{{ d.hoTenSVDeXuat ? ' – ' + d.hoTenSVDeXuat : '' }}
                  </nz-tag>
                } @else {
                  <nz-tag nzColor="blue">GV đề xuất</nz-tag>
                }
              </div>
            </td>
            <td>{{ d.maBoMon }}</td>
            <td>{{ loai(d.loaiDeTai) }}</td>
            <td class="so">
              <nz-tag [nzColor]="d.soSVDaNhan >= d.maxSV ? 'green' : 'default'">
                {{ d.soSVDaNhan }}/{{ d.maxSV }}
              </nz-tag>
            </td>
            <td>
              <nz-tag [nzColor]="trangThai(d.trangThaiDuyet).color">
                {{
                  d.trangThaiDuyet === 'Nhap'
                    ? 'Chờ GV xác nhận'
                    : trangThai(d.trangThaiDuyet).label
                }}
              </nz-tag>
            </td>
            <td class="hanh-dong">
              @if (d.trangThaiDuyet === 'Nhap') {
                <button nz-button nzSize="small" class="upm-btn-confirm" (click)="xacNhan(d, true)">
                  Nhận hướng dẫn
                </button>
                <button nz-button nzSize="small" nzDanger (click)="xacNhan(d, false)">
                  Từ chối
                </button>
              } @else if (d.trangThaiDuyet === 'DaDuyet') {
                @if ((d.soSVChoDuyet ?? 0) > 0) {
                  <button nz-button nzType="primary" nzSize="small" (click)="moDangKy(d)">
                    Duyệt SV đăng ký ({{ d.soSVChoDuyet }} chờ)
                  </button>
                } @else {
                  <button nz-button nzSize="small" (click)="moDangKy(d)">DS SV đăng ký</button>
                }
              } @else {
                <span class="phu">—</span>
              }
            </td>
          </tr>
        } @empty {
          <tr>
            <td colspan="6"><nz-empty nzNotFoundContent="Chưa có đề tài nào trong mục này." /></td>
          </tr>
        }
      </tbody>
    </nz-table>

    <nz-drawer
      [nzVisible]="formMo()"
      [nzWidth]="480"
      nzTitle="Đề xuất đề tài mới"
      (nzOnClose)="formMo.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form nz-form nzLayout="vertical" [formGroup]="form" (ngSubmit)="luu()">
          <nz-form-item>
            <nz-form-label nzRequired>Tên đề tài</nz-form-label>
            <nz-form-control nzErrorTip="Từ 1 đến 500 ký tự">
              <input nz-input formControlName="tenDeTai" maxlength="500" />
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label>Mô tả</nz-form-label>
            <nz-form-control>
              <textarea nz-input formControlName="moTa" rows="3" maxlength="4000"></textarea>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Bộ môn</nz-form-label>
            <nz-form-control nzErrorTip="Chọn bộ môn">
              <nz-select formControlName="boMonId" nzPlaceHolder="Chọn bộ môn">
                @for (b of boMons(); track b.id) {
                  <nz-option [nzValue]="b.id" [nzLabel]="b.tenBM + ' · ' + b.tenKhoa" />
                }
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Loại đề tài</nz-form-label>
            <nz-form-control>
              <nz-select formControlName="loaiDeTai">
                @for (l of loaiLuaChon; track l.value) {
                  <nz-option [nzValue]="l.value" [nzLabel]="l.label" />
                }
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Số SV tối đa</nz-form-label>
            <nz-form-control
              nzExtra="Mặc định 1. Nhóm 2–3 SV chỉ với đề tài chế tạo / hệ thống và Bộ môn duyệt."
            >
              <nz-input-number formControlName="maxSV" [nzMin]="1" [nzMax]="3" [nzStep]="1" />
            </nz-form-control>
          </nz-form-item>
          <button
            nz-button
            nzType="primary"
            type="submit"
            [disabled]="form.invalid"
            [nzLoading]="dangLuu()"
          >
            Gửi Bộ môn duyệt
          </button>
        </form>
        @if (canhBao(); as trung) {
          @if (trung.length > 0) {
            <nz-alert
              class="mt"
              nzType="warning"
              nzShowIcon
              nzMessage="Đề tài này giống đề tài các đợt trước"
              [nzDescription]="moTaTrung"
            />
            <ng-template #moTaTrung>
              <ul>
                @for (t of trung; track t.id) {
                  <li>
                    {{ t.tenDeTai }} – {{ t.maDot }} ({{ t.namHoc }}), độ giống
                    {{ t.doTuongDong * 100 | number: '1.0-0' }}%
                  </li>
                }
              </ul>
            </ng-template>
          }
        }
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="dangKyCua() !== null"
      [nzWidth]="660"
      [nzTitle]="'Duyệt sinh viên đăng ký – ' + (dangKyCua()?.tenDeTai ?? '')"
      (nzOnClose)="dangKyCua.set(null)"
    >
      <ng-container *nzDrawerContent>
        <nz-alert
          class="mb-12"
          nzType="info"
          nzShowIcon
          [nzMessage]="
            'Chỉ tiêu đề tài: ' +
            (dangKyCua()?.soSVDaNhan ?? 0) +
            '/' +
            (dangKyCua()?.maxSV ?? 1) +
            ' sinh viên. Khi duyệt đủ số lượng, đề tài tự động khóa nhận thêm.'
          "
        />
        <nz-table
          nzSize="small"
          [nzData]="dangKy()"
          [nzShowPagination]="false"
          [nzLoading]="dangTaiDangKy()"
        >
          <thead>
            <tr>
              <th>Mã SV</th>
              <th>Họ tên</th>
              <th nzAlign="right">Thứ tự NV</th>
              <th>Trạng thái</th>
              <th>Quyết định</th>
            </tr>
          </thead>
          <tbody>
            @for (k of dangKy(); track k.id) {
              <tr>
                <td>{{ k.maSV }}</td>
                <td>{{ k.hoTen }}</td>
                <td class="so">NV{{ k.thuTuNguyenVong }}</td>
                <td>
                  <nz-tag [nzColor]="nguyenVong(k.trangThai).color">{{
                    nguyenVong(k.trangThai).label
                  }}</nz-tag>
                </td>
                <td class="hanh-dong">
                  @if (k.trangThai === 'ChoDuyet') {
                    <button
                      nz-button
                      nzSize="small"
                      class="upm-btn-confirm"
                      (click)="duyetSv(k, true)"
                    >
                      Duyệt nhận SV
                    </button>
                    <button nz-button nzSize="small" nzDanger (click)="duyetSv(k, false)">
                      Từ chối
                    </button>
                  }
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="5">
                  <nz-empty
                    nzNotFoundContent="Chưa có sinh viên nào đăng ký nguyện vọng vào đề tài này."
                  />
                </td>
              </tr>
            }
          </tbody>
        </nz-table>
      </ng-container>
    </nz-drawer>
  `,
  styles: `
    .nhom-uu-tien + .nhom-uu-tien {
      margin-top: 12px;
      padding-top: 10px;
      border-top: 1px dashed #fcd34d;
    }
    .tieu-de-nhom {
      font-size: 13px;
      font-weight: 650;
      color: #78350f;
      margin-bottom: 8px;
    }
    .ds-de-xuat {
      display: grid;
      gap: 8px;
    }
    .the-de-xuat {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 12px;
      background: #fff;
      border: 1px solid #fde68a;
      border-radius: 8px;
      padding: 10px 14px;
    }
    .dong-ten {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 6px;
    }
    .nut-nhanh {
      display: flex;
      gap: 8px;
      flex-shrink: 0;
    }
    .thanh {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 10px;
      margin-bottom: 12px;
    }
    .bo-loc {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }
    .tag-dem {
      margin-left: 6px;
      margin-right: 0;
    }
    .ten-de-tai {
      font-weight: 600;
    }
    .dong-can-xu-ly td {
      background: #fffdf5 !important;
    }
    .phu {
      color: var(--upm-muted);
      font-size: 12.5px;
    }
    .nhan-phu {
      margin-top: 4px;
    }
    .so {
      text-align: right;
    }
    .mt {
      margin-top: 12px;
    }
    .mb-12 {
      display: block;
      margin-bottom: 12px;
    }
    .hanh-dong {
      white-space: nowrap;
    }
    .hanh-dong button + button {
      margin-left: 6px;
    }
  `,
})
export class TabGvComponent {
  readonly dotId = input.required<number>();
  readonly locMacDinh = input<BoLocDeTaiGv | null>(null);

  private readonly api = inject(DeTaiService);
  private readonly viecCho = inject(ViecChoXuLyService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loai = nhanLoaiDeTai;
  protected readonly trangThai = nhanTrangThaiDeTai;
  protected readonly nguyenVong = nhanNguyenVong;
  protected readonly loaiLuaChon = LOAI_DE_TAI_LUA_CHON;

  protected readonly items = signal<DeTaiItem[]>([]);
  protected readonly boLoc = signal<BoLocDeTaiGv>('TAT_CA');
  protected readonly dangTai = signal(false);
  protected readonly boMons = signal<BoMonTomTat[]>([]);
  protected readonly formMo = signal(false);
  protected readonly dangLuu = signal(false);
  protected readonly canhBao = signal<DeTaiItem['trungVoi'] | null>(null);
  protected readonly dangKyCua = signal<DeTaiItem | null>(null);
  protected readonly dangKy = signal<DangKyNguyenVongItem[]>([]);
  protected readonly dangTaiDangKy = signal(false);

  protected readonly svDeXuatDs = computed(() =>
    this.items().filter((d) => d.nguonDeXuat === 'SV'),
  );
  protected readonly svDeXuatChoXacNhan = computed(() =>
    this.items().filter((d) => d.nguonDeXuat === 'SV' && d.trangThaiDuyet === 'Nhap'),
  );
  protected readonly deTaiCoSvChoDuyet = computed(() =>
    this.items().filter((d) => d.trangThaiDuyet === 'DaDuyet' && (d.soSVChoDuyet ?? 0) > 0),
  );
  protected readonly tongSvChoDuyetNv = computed(() =>
    this.deTaiCoSvChoDuyet().reduce((acc, d) => acc + (d.soSVChoDuyet ?? 0), 0),
  );
  protected readonly dangQuanLyDs = computed(() =>
    this.items().filter((d) => d.trangThaiDuyet === 'DaDuyet'),
  );
  protected readonly choBmDuyetDs = computed(() =>
    this.items().filter((d) => d.trangThaiDuyet === 'ChoDuyet'),
  );
  protected readonly danhSachLoc = computed(() => {
    switch (this.boLoc()) {
      case 'SV_DE_XUAT':
        return this.svDeXuatDs();
      case 'CHO_DUYET_SV':
        return this.deTaiCoSvChoDuyet();
      case 'DANG_QUAN_LY':
        return this.dangQuanLyDs();
      case 'CHO_BM_DUYET':
        return this.choBmDuyetDs();
      default:
        return this.items();
    }
  });

  protected readonly form: FormGroup<DeTaiControls> = inject(NonNullableFormBuilder).group({
    tenDeTai: ['', [Validators.required, Validators.maxLength(500)]],
    moTa: [''],
    boMonId: new FormControl<number | null>(null, Validators.required),
    loaiDeTai: ['LyThuyet', Validators.required],
    maxSV: [1, [Validators.required, Validators.min(1), Validators.max(3)]],
  });

  constructor() {
    effect(() => {
      const loc = this.locMacDinh();
      if (loc) {
        untracked(() => this.boLoc.set(loc));
      }
    });

    effect(() => {
      const dotId = this.dotId();
      untracked(() => {
        this.tai();
        this.api
          .deTaiBoMon({ dotId })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((b) => this.boMons.set(b));
      });
    });
  }

  protected moForm(): void {
    this.form.reset({ tenDeTai: '', moTa: '', boMonId: null, loaiDeTai: 'LyThuyet', maxSV: 1 });
    this.canhBao.set(null);
    this.formMo.set(true);
  }

  protected luu(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.dangLuu.set(true);
    this.api
      .deTaiGvDeXuat({
        body: {
          dotId: this.dotId(),
          boMonId: v.boMonId!,
          tenDeTai: v.tenDeTai.trim(),
          moTa: v.moTa.trim() || null,
          loaiDeTai: v.loaiDeTai as never,
          maxSV: v.maxSV,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (d) => {
          this.dangLuu.set(false);
          this.message.success('Đã gửi đề tài cho Bộ môn duyệt.');
          this.canhBao.set(d.trungVoi);
          this.tai();
          this.viecCho.lamMoi();
          if (d.trungVoi.length === 0) this.formMo.set(false);
        },
        error: () => this.dangLuu.set(false),
      });
  }

  protected xacNhan(d: DeTaiItem, dongY: boolean): void {
    this.api
      .deTaiGvXacNhan({ id: d.id, body: { dongY } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.message.success(
          dongY ? 'Đã nhận hướng dẫn; chờ Bộ môn duyệt.' : 'Đã từ chối đề xuất của sinh viên.',
        );
        this.tai();
        this.viecCho.lamMoi();
      });
  }

  protected moDangKy(d: DeTaiItem): void {
    this.dangKyCua.set(d);
    this.taiDangKy(d.id);
  }

  protected duyetSv(k: DangKyNguyenVongItem, dongY: boolean): void {
    const deTai = this.dangKyCua();
    if (!deTai) return;
    this.api
      .deTaiGvDuyetDangKy({ id: deTai.id, body: { svTrongDotId: k.svTrongDotId, dongY } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.message.success(dongY ? 'Đã duyệt nhận sinh viên.' : 'Đã từ chối nguyện vọng.');
        this.taiDangKy(deTai.id);
        this.tai();
        this.viecCho.lamMoi();
      });
  }

  private taiDangKy(deTaiId: number): void {
    this.dangTaiDangKy.set(true);
    this.api
      .deTaiDanhSachDangKy({ id: deTaiId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.dangKy.set(ds);
          this.dangTaiDangKy.set(false);
        },
        error: () => this.dangTaiDangKy.set(false),
      });
  }

  private tai(): void {
    this.dangTai.set(true);
    this.api
      .deTaiCuaToi({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.items.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
