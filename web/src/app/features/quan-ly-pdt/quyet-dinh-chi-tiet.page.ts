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
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzDatePickerModule } from 'ng-zorro-antd/date-picker';
import { NzDescriptionsModule } from 'ng-zorro-antd/descriptions';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzPopconfirmModule } from 'ng-zorro-antd/popconfirm';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { DotDatnItem } from '../../api/models/dot-datn-item';
import type { HoSoXetGiaoItem } from '../../api/models/ho-so-xet-giao-item';
import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { LoaiQuyetDinh } from '../../api/models/loai-quyet-dinh';
import type { QuyetDinhChiTietItem } from '../../api/models/quyet-dinh-chi-tiet-item';
import type { QuyetDinhDoiTuongItem } from '../../api/models/quyet-dinh-doi-tuong-item';
import { DotDatnService } from '../../api/services/dot-datn.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { QuyetDinhService } from '../../api/services/quyet-dinh.service';
import { TepDinhKemService } from '../../api/services/tep-dinh-kem.service';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { luuTepVeMay } from '../dot-datn/bang-diem-excel.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import {
  dateTuNgayIso,
  ngayIsoTuDate,
  tenLoaiQuyetDinh,
  tenTrangThaiQuyetDinh,
} from './quan-ly-pdt.helpers';
import { QuyetDinhTepService } from './quyet-dinh-tep.service';

const LOAI: LoaiQuyetDinh[] = ['GiaoDATN', 'DieuChinh', 'ThanhLapHD', 'SuaDiem', 'Khac'];

/**
 * Chi tiết và vòng đời quyết định (Phần 13.5, P2.1c, P2.4): sửa NHÁP (số, ngày, loại, người ký, ghi chú), gắn bản scan,
 * gắn/bỏ đối tượng (SV trong đợt, hội đồng) khi còn nháp, BAN HÀNH (bắt buộc số và scan; khóa dữ liệu liên quan),
 * và tạo quyết định ĐIỀU CHỈNH từ quyết định đã ban hành.
 */
@Component({
  selector: 'app-quyet-dinh-chi-tiet-page',
  imports: [
    DatePipe,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzCardModule,
    NzDatePickerModule,
    NzDescriptionsModule,
    NzInputModule,
    NzPopconfirmModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item>Quản lý PĐT</nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a routerLink="/quan-ly-pdt/quyet-dinh">Quyết định</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>{{ qd()?.soQuyetDinh ?? '…' }}</nz-breadcrumb-item>
    </nz-breadcrumb>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    @if (qd(); as q) {
      <h1>
        Quyết định {{ q.soQuyetDinh }}
        <nz-tag [nzColor]="q.trangThai === 'BanHanh' ? 'gold' : 'default'">{{
          tenTrangThai(q.trangThai)
        }}</nz-tag>
        <nz-tag>{{ tenLoai(q.loaiQD) }}</nz-tag>
      </h1>

      @if (q.quyetDinhGocId; as goc) {
        <p>
          Điều chỉnh của quyết định <a [routerLink]="['/quan-ly-pdt/quyet-dinh', goc]">#{{ goc }}</a
          >.
        </p>
      }

      @if (q.trangThai === 'BanHanh') {
        <nz-alert
          class="mb"
          nzType="info"
          nzShowIcon
          nzMessage="Đã ban hành: số, bản scan và dữ liệu liên quan đã khóa. Muốn thay đổi, tạo quyết định điều chỉnh bên dưới."
        />
      }

      <nz-card class="mb" nzTitle="Thông tin quyết định">
        @if (q.trangThai === 'Nhap') {
          <form [formGroup]="formSua" (ngSubmit)="luuNhap()">
            <div class="luoi">
              <label>
                Số quyết định
                <input nz-input formControlName="soQuyetDinh" maxlength="50" />
                @if (formSua.controls.soQuyetDinh.touched && formSua.controls.soQuyetDinh.invalid) {
                  <span class="loi-truong">Nhập số quyết định (tối đa 50 ký tự).</span>
                }
              </label>
              <label>
                Ngày ký
                <nz-date-picker
                  formControlName="ngayKy"
                  nzFormat="dd/MM/yyyy"
                  style="width: 100%"
                />
              </label>
              <label>
                Loại quyết định
                <nz-select formControlName="loaiQD" style="width: 100%">
                  @for (l of loaiChon; track l) {
                    <nz-option [nzValue]="l" [nzLabel]="tenLoai(l)" />
                  }
                </nz-select>
              </label>
              <label>
                Người ký
                <input nz-input formControlName="nguoiKy" maxlength="200" />
              </label>
              <label class="toan-bo">
                Ghi chú
                <textarea nz-input formControlName="ghiChu" rows="2" maxlength="1000"></textarea>
              </label>
            </div>
            <div class="hang-nut">
              <button nz-button nzType="primary" type="submit" [nzLoading]="dangLuu()">
                Lưu nháp
              </button>
            </div>
          </form>
        } @else {
          <nz-descriptions nzBordered nzSize="small" [nzColumn]="2">
            <nz-descriptions-item nzTitle="Ngày ký">{{
              q.ngayKy | date: 'dd/MM/yyyy'
            }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="Người ký">{{ q.nguoiKy ?? '—' }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="Ghi chú">{{ q.ghiChu ?? '—' }}</nz-descriptions-item>
            <nz-descriptions-item nzTitle="Số đối tượng">{{ q.soDoiTuong }}</nz-descriptions-item>
          </nz-descriptions>
        }
      </nz-card>

      <nz-card class="mb" nzTitle="Bản scan">
        @if (q.fileScanId; as tepId) {
          <p>
            Đã gắn bản scan.
            <button nz-button nzType="link" (click)="taiBanScan(tepId)">Tải bản scan</button>
          </p>
        } @else {
          <p>Chưa có bản scan.</p>
        }
        @if (q.trangThai === 'Nhap') {
          <input
            type="file"
            accept=".pdf,.docx"
            aria-label="Chọn bản scan quyết định"
            (change)="chonScan($event)"
          />
        }
      </nz-card>

      <nz-card class="mb" nzTitle="Đối tượng chịu tác động">
        <nz-table [nzShowPagination]="false" nzSize="small">
          <thead>
            <tr>
              <th>Đối tượng</th>
              @if (q.trangThai === 'Nhap') {
                <th>Thao tác</th>
              }
            </tr>
          </thead>
          <tbody>
            @for (d of doiTuong(); track d.id) {
              <tr>
                <td>{{ nhanDoiTuong(d) }}</td>
                @if (q.trangThai === 'Nhap') {
                  <td>
                    <button
                      nz-button
                      nzDanger
                      nzSize="small"
                      nz-popconfirm
                      nzPopconfirmTitle="Bỏ đối tượng này khỏi quyết định?"
                      (nzOnConfirm)="boDoiTuong(d.id)"
                    >
                      Bỏ
                    </button>
                  </td>
                }
              </tr>
            } @empty {
              <tr>
                <td colspan="2">Chưa gắn đối tượng nào.</td>
              </tr>
            }
          </tbody>
        </nz-table>

        @if (q.trangThai === 'Nhap') {
          <div class="them-doi-tuong">
            <nz-select
              [ngModel]="dotChon()"
              (ngModelChange)="chonDot($event)"
              nzPlaceHolder="Chọn đợt để thêm đối tượng"
              style="min-width: 260px"
            >
              @for (dot of dotOptions(); track dot.id) {
                <nz-option [nzValue]="dot.id" [nzLabel]="dot.maDot + ' – ' + dot.tenDot" />
              }
            </nz-select>
            <nz-select
              [formControl]="formThemSV"
              nzShowSearch
              nzServerSearch
              nzPlaceHolder="Tìm sinh viên (MSSV, tên)"
              style="min-width: 260px"
              (nzOnSearch)="timSinhVien($event)"
            >
              @for (h of hoSoOptions(); track h.id) {
                <nz-option [nzValue]="h.id" [nzLabel]="h.maSV + ' – ' + h.hoTen" />
              }
            </nz-select>
            <button nz-button [disabled]="!formThemSV.value" (click)="themSinhVien()">
              Thêm sinh viên
            </button>
            <nz-select
              [formControl]="formThemHD"
              nzPlaceHolder="Chọn hội đồng"
              style="min-width: 260px"
            >
              @for (hd of hoiDongOptions(); track hd.id) {
                <nz-option [nzValue]="hd.id" [nzLabel]="hd.maHD + ' – ' + hd.tenHD" />
              }
            </nz-select>
            <button nz-button [disabled]="!formThemHD.value" (click)="themHoiDong()">
              Thêm hội đồng
            </button>
          </div>
        }
      </nz-card>

      @if (q.trangThai === 'Nhap') {
        <nz-card class="mb" nzTitle="Ban hành">
          <p>
            Ban hành cần số quyết định và bản scan đã lưu. Sau khi ban hành, dữ liệu liên quan bị
            khóa.
          </p>
          @if (lyDoKhongBanHanh(); as ly) {
            <nz-alert class="mb" nzType="warning" nzShowIcon [nzMessage]="ly" />
          }
          <button
            nz-button
            nzType="primary"
            nzDanger
            [disabled]="!coTheBanHanh()"
            nz-popconfirm
            nzPopconfirmTitle="Sau khi ban hành sẽ khóa dữ liệu liên quan. Chỉ có thể sửa bằng quyết định điều chỉnh. Tiếp tục?"
            (nzOnConfirm)="banHanh()"
          >
            Ban hành
          </button>
        </nz-card>
      }

      @if (q.trangThai === 'BanHanh') {
        <nz-card class="mb" nzTitle="Quyết định điều chỉnh">
          @if (dieuChinh().length > 0) {
            <ul>
              @for (dc of dieuChinh(); track dc.id) {
                <li>
                  <a [routerLink]="['/quan-ly-pdt/quyet-dinh', dc.id]">{{ dc.soQuyetDinh }}</a>
                  – {{ dc.ngayKy | date: 'dd/MM/yyyy' }} ({{ tenTrangThai(dc.trangThai) }})
                </li>
              }
            </ul>
          }
          @if (!dangMoDieuChinh()) {
            <button nz-button (click)="dangMoDieuChinh.set(true)">Tạo quyết định điều chỉnh</button>
          } @else {
            <form [formGroup]="formDieuChinh" (ngSubmit)="taoDieuChinh()">
              <div class="luoi">
                <label>
                  Số quyết định điều chỉnh (tự tăng nếu để trống)
                  <input
                    nz-input
                    formControlName="soQuyetDinh"
                    maxlength="50"
                    placeholder="Tự động tăng nếu để trống (VD: QD001)"
                  />
                </label>
                <label>
                  Ngày ký
                  <nz-date-picker
                    formControlName="ngayKy"
                    nzFormat="dd/MM/yyyy"
                    style="width: 100%"
                  />
                </label>
                <label>
                  Người ký
                  <input nz-input formControlName="nguoiKy" maxlength="200" />
                </label>
                <label class="toan-bo">
                  Ghi chú
                  <textarea nz-input formControlName="ghiChu" rows="2" maxlength="1000"></textarea>
                </label>
              </div>
              <div class="hang-nut">
                <button nz-button (click)="dangMoDieuChinh.set(false)" type="button">Hủy</button>
                <button nz-button nzType="primary" type="submit" [nzLoading]="dangDieuChinh()">
                  Tạo nháp điều chỉnh
                </button>
              </div>
            </form>
          }
        </nz-card>
      }
    }
  `,
  styles: `
    .mb {
      display: block;
      margin-bottom: 16px;
    }
    .luoi {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(220px, 1fr));
      gap: 12px;
    }
    .luoi label {
      display: grid;
      gap: 4px;
    }
    .toan-bo {
      grid-column: 1 / -1;
    }
    .loi-truong {
      color: #cf1322;
      font-size: 12px;
    }
    .hang-nut {
      margin-top: 12px;
      display: flex;
      gap: 8px;
      justify-content: flex-end;
    }
    .them-doi-tuong {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      align-items: center;
      margin-top: 12px;
    }
  `,
})
export class QuyetDinhChiTietPage implements OnInit {
  private readonly api = inject(QuyetDinhService);
  private readonly dotApi = inject(DotDatnService);
  private readonly hoiDongApi = inject(HoiDongService);
  private readonly tepApi = inject(TepDinhKemService);
  private readonly gioiHanTep = inject(GioiHanTepService);
  private readonly tepQuyetDinh = inject(QuyetDinhTepService);
  private readonly router = inject(Router);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  /** :id của route (withComponentInputBinding). */
  readonly id = input.required({ transform: numberAttribute });

  protected readonly loaiChon = LOAI;
  protected readonly tenLoai = tenLoaiQuyetDinh;
  protected readonly tenTrangThai = tenTrangThaiQuyetDinh;

  readonly chiTiet = signal<QuyetDinhChiTietItem | null>(null);
  readonly loi = signal<string | null>(null);
  readonly dangLuu = signal(false);
  readonly dangTaiScan = signal(false);
  readonly dangDieuChinh = signal(false);
  readonly dangMoDieuChinh = signal(false);

  readonly qd = computed(() => this.chiTiet()?.quyetDinh ?? null);
  readonly doiTuong = computed<QuyetDinhDoiTuongItem[]>(() => this.chiTiet()?.doiTuong ?? []);
  readonly dieuChinh = computed(() => this.chiTiet()?.dieuChinh ?? []);

  /** Lý do chưa ban hành được (cùng điều kiện máy chủ kiểm); null khi đủ điều kiện. */
  readonly lyDoKhongBanHanh = computed<string | null>(() => {
    const q = this.qd();
    if (!q || q.trangThai !== 'Nhap') return null;
    if (!q.soQuyetDinh?.trim()) return 'Thiếu số quyết định.';
    if (!q.fileScanId) return 'Thiếu bản scan: gắn bản scan trước khi ban hành.';
    return null;
  });
  readonly coTheBanHanh = computed(
    () => this.lyDoKhongBanHanh() === null && this.qd()?.trangThai === 'Nhap',
  );

  readonly formSua = new FormGroup({
    soQuyetDinh: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(50)],
    }),
    ngayKy: new FormControl<Date | null>(null, Validators.required),
    loaiQD: new FormControl<LoaiQuyetDinh | null>(null, Validators.required),
    nguoiKy: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    ghiChu: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
  });

  readonly formDieuChinh = new FormGroup({
    soQuyetDinh: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(50)],
    }),
    ngayKy: new FormControl<Date | null>(null, Validators.required),
    nguoiKy: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    ghiChu: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
  });

  readonly formThemSV = new FormControl<number | null>(null);
  readonly formThemHD = new FormControl<number | null>(null);
  readonly dotChon = signal<number | null>(null);
  readonly dotOptions = signal<DotDatnItem[]>([]);
  readonly hoSoOptions = signal<HoSoXetGiaoItem[]>([]);
  readonly hoiDongOptions = signal<HoiDongItem[]>([]);

  ngOnInit(): void {
    this.taiChiTiet();
    this.dotApi
      .dotDatnDanhSach({ pageSize: 100 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => this.dotOptions.set([...kq.items]),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  nhanDoiTuong(d: QuyetDinhDoiTuongItem): string {
    if (d.maSV) return `Sinh viên ${d.maSV}`;
    if (d.hoiDongId) return `Hội đồng #${d.hoiDongId}`;
    if (d.phanCongId) return `Phân công #${d.phanCongId}`;
    if (d.diemDATNId) return `Điểm ĐATN #${d.diemDATNId}`;
    return `Đối tượng #${d.id}`;
  }

  taiChiTiet(): void {
    this.loi.set(null);
    this.api
      .quyetDinhChiTiet({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ct) => {
          this.chiTiet.set(ct);
          this.napFormSua(ct);
        },
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  luuNhap(): void {
    if (this.formSua.invalid) {
      this.formSua.markAllAsTouched();
      return;
    }
    const v = this.formSua.getRawValue();
    if (!v.ngayKy || !v.loaiQD) return;
    this.dangLuu.set(true);
    this.api
      .quyetDinhCapNhat({
        id: this.id(),
        body: {
          soQuyetDinh: v.soQuyetDinh.trim(),
          ngayKy: ngayIsoTuDate(v.ngayKy),
          loaiQD: v.loaiQD,
          nguoiKy: v.nguoiKy.trim() || null,
          ghiChu: v.ghiChu.trim() || null,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.message.success('Đã lưu nháp.');
          this.taiChiTiet();
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangLuu.set(false);
        },
      });
  }

  /** Gắn bản scan: kiểm dung lượng trước (loại tệp khác), tải lên, rồi gắn vào nháp. */
  chonScan(event: Event): void {
    const input = event.target as HTMLInputElement;
    const tep = input.files?.[0];
    if (!tep) return;
    this.gioiHanTep
      .kiemFile(tep, 'TaiLieuKhac')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((loi) => {
        if (loi) {
          this.loi.set(loi);
          input.value = '';
          return;
        }
        this.dangTaiScan.set(true);
        this.tepApi
          .tepTaiLen({ body: { File: tep } })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: (kq) => this.ganScan(kq.tepId),
            error: (e: unknown) => {
              this.loi.set(thongBaoLoi(e));
              input.value = '';
            },
          });
      });
  }

  taiBanScan(tepId: number): void {
    this.tepQuyetDinh
      .taiBanScan(tepId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  chonDot(dotId: number | null): void {
    this.dotChon.set(dotId);
    this.hoSoOptions.set([]);
    this.hoiDongOptions.set([]);
    this.formThemSV.setValue(null);
    this.formThemHD.setValue(null);
    if (dotId === null) return;
    this.hoiDongApi
      .hoiDongDanhSach({ dotId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => this.hoiDongOptions.set([...ds]),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
    this.timSinhVien('');
  }

  timSinhVien(tuKhoa: string): void {
    const dotId = this.dotChon();
    if (dotId === null) return;
    this.dotApi
      .dotDatnHoSo({ id: dotId, q: tuKhoa.trim() || undefined, pageSize: 20 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => this.hoSoOptions.set([...kq.items]),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  themSinhVien(): void {
    const svTrongDotId = this.formThemSV.value;
    if (svTrongDotId === null) return;
    this.ganDoiTuong({ svTrongDotId });
    this.formThemSV.setValue(null);
  }

  themHoiDong(): void {
    const hoiDongId = this.formThemHD.value;
    if (hoiDongId === null) return;
    this.ganDoiTuong({ hoiDongId });
    this.formThemHD.setValue(null);
  }

  boDoiTuong(doiTuongId: number): void {
    this.api
      .quyetDinhBoDoiTuong({ id: this.id(), doiTuongId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ct) => this.chiTiet.set(ct),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  banHanh(): void {
    if (!this.coTheBanHanh()) return;
    this.api
      .quyetDinhBanHanh({ id: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.message.success('Đã ban hành quyết định. Dữ liệu liên quan đã khóa.');
          this.taiChiTiet();
        },
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  taoDieuChinh(): void {
    if (this.formDieuChinh.invalid) {
      this.formDieuChinh.markAllAsTouched();
      return;
    }
    const v = this.formDieuChinh.getRawValue();
    if (!v.ngayKy) return;
    this.dangDieuChinh.set(true);
    this.api
      .quyetDinhDieuChinh({
        id: this.id(),
        body: {
          soQuyetDinh: v.soQuyetDinh.trim(),
          ngayKy: ngayIsoTuDate(v.ngayKy),
          nguoiKy: v.nguoiKy.trim() || null,
          ghiChu: v.ghiChu.trim() || null,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (dc) => {
          this.dangDieuChinh.set(false);
          this.message.success('Đã tạo quyết định điều chỉnh (nháp).');
          this.router.navigate(['/quan-ly-pdt/quyet-dinh', dc.id]);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangDieuChinh.set(false);
        },
      });
  }

  private ganDoiTuong(body: { svTrongDotId?: number; hoiDongId?: number }): void {
    this.api
      .quyetDinhGanDoiTuong({ id: this.id(), body })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ct) => this.chiTiet.set(ct),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }

  private ganScan(tepId: number): void {
    this.api
      .quyetDinhGanFileScan({ id: this.id(), body: { fileId: tepId } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangTaiScan.set(false);
          this.message.success('Đã gắn bản scan.');
          this.taiChiTiet();
        },
        error: (e: unknown) => {
          this.dangTaiScan.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  private napFormSua(ct: QuyetDinhChiTietItem): void {
    const q = ct.quyetDinh;
    if (q.trangThai !== 'Nhap') return;
    this.formSua.patchValue({
      soQuyetDinh: q.soQuyetDinh,
      ngayKy: dateTuNgayIso(q.ngayKy),
      loaiQD: q.loaiQD,
      nguoiKy: q.nguoiKy ?? '',
      ghiChu: q.ghiChu ?? '',
    });
  }
}
