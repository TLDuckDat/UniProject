import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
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
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzPaginationModule } from 'ng-zorro-antd/pagination';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { LoaiQuyetDinh } from '../../api/models/loai-quyet-dinh';
import type { QuyetDinhItem } from '../../api/models/quyet-dinh-item';
import type { TrangThaiQuyetDinh } from '../../api/models/trang-thai-quyet-dinh';
import { QuyetDinhService } from '../../api/services/quyet-dinh.service';
import { AuthService } from '../../core/auth/auth.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import { ngayIsoTuDate, tenLoaiQuyetDinh, tenTrangThaiQuyetDinh } from './quan-ly-pdt.helpers';

const CO_TRANG = 20;
const LOAI: LoaiQuyetDinh[] = ['GiaoDATN', 'DieuChinh', 'ThanhLapHD', 'SuaDiem', 'Khac'];
const TRANG_THAI: TrangThaiQuyetDinh[] = ['Nhap', 'BanHanh'];

/**
 * Quản lý tập trung quyết định (Phần 13.5): danh sách lọc theo loại và trạng thái trong phạm vi cơ sở,
 * tạo quyết định NHÁP (cơ sở làm việc hiện tại). Sửa nháp, gắn scan, ban hành và điều chỉnh làm ở trang chi tiết.
 */
@Component({
  selector: 'app-quyet-dinh-danh-sach-page',
  imports: [
    DatePipe,
    FormsModule,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzCardModule,
    NzDatePickerModule,
    NzInputModule,
    NzPaginationModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
    ReactiveFormsModule,
    RouterLink,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item>Quản lý PĐT</nz-breadcrumb-item>
      <nz-breadcrumb-item>Quyết định</nz-breadcrumb-item>
    </nz-breadcrumb>

    <div class="tieu-de">
      <h1>Quyết định</h1>
      <button nz-button nzType="primary" (click)="moTaoNhap()">
        {{ dangMoTao() ? 'Đóng' : 'Tạo quyết định nháp' }}
      </button>
    </div>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    @if (dangMoTao()) {
      <nz-card class="tao" nzTitle="Quyết định nháp mới">
        <form [formGroup]="formTao" (ngSubmit)="tao()">
          <div class="luoi">
            <label>
              Số quyết định (tự tăng nếu để trống)
              <input
                nz-input
                formControlName="soQuyetDinh"
                maxlength="50"
                placeholder="Tự động tăng nếu để trống (VD: QD001)"
              />
              @if (formTao.controls.soQuyetDinh.touched && formTao.controls.soQuyetDinh.invalid) {
                <span class="loi-truong">Số quyết định tối đa 50 ký tự.</span>
              }
            </label>
            <label>
              Ngày ký
              <nz-date-picker formControlName="ngayKy" nzFormat="dd/MM/yyyy" style="width: 100%" />
              @if (formTao.controls.ngayKy.touched && formTao.controls.ngayKy.invalid) {
                <span class="loi-truong">Chọn ngày ký.</span>
              }
            </label>
            <label>
              Loại quyết định
              <nz-select formControlName="loaiQD" nzPlaceHolder="Chọn loại" style="width: 100%">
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
            <button nz-button nzType="primary" type="submit" [nzLoading]="dangTao()">
              Tạo nháp
            </button>
          </div>
        </form>
      </nz-card>
    }

    <div class="loc">
      <nz-select
        [ngModel]="loai()"
        (ngModelChange)="doiLoai($event)"
        nzPlaceHolder="Tất cả loại"
        nzAllowClear
        style="min-width: 220px"
      >
        @for (l of loaiChon; track l) {
          <nz-option [nzValue]="l" [nzLabel]="tenLoai(l)"></nz-option>
        }
      </nz-select>
      <nz-select
        [ngModel]="trangThai()"
        (ngModelChange)="doiTrangThai($event)"
        nzPlaceHolder="Tất cả trạng thái"
        nzAllowClear
        style="min-width: 220px"
      >
        @for (t of trangThaiChon; track t) {
          <nz-option [nzValue]="t" [nzLabel]="tenTrangThai(t)"></nz-option>
        }
      </nz-select>
    </div>

    @if (!dangTai() && ds().length === 0) {
      <p>Chưa có quyết định nào.</p>
    } @else {
      <nz-table [nzShowPagination]="false" [nzLoading]="dangTai()" nzSize="small">
        <thead>
          <tr>
            <th>Số quyết định</th>
            <th>Loại</th>
            <th>Ngày ký</th>
            <th>Người ký</th>
            <th>Đối tượng</th>
            <th>Trạng thái</th>
            <th>Bản scan</th>
          </tr>
        </thead>
        <tbody>
          @for (qd of ds(); track qd.id) {
            <tr>
              <td>
                <a [routerLink]="['/quan-ly-pdt/quyet-dinh', qd.id]">{{ qd.soQuyetDinh }}</a>
              </td>
              <td>{{ tenLoai(qd.loaiQD) }}</td>
              <td>{{ qd.ngayKy | date: 'dd/MM/yyyy' }}</td>
              <td>{{ qd.nguoiKy ?? '—' }}</td>
              <td>{{ qd.soDoiTuong }}</td>
              <td>
                @if (qd.trangThai === 'BanHanh') {
                  <nz-tag nzColor="gold">Ban hành (đã khóa)</nz-tag>
                } @else {
                  <nz-tag>Nháp</nz-tag>
                }
              </td>
              <td>{{ qd.fileScanId ? 'Có' : '—' }}</td>
            </tr>
          }
        </tbody>
      </nz-table>

      <nz-pagination
        class="phan-trang"
        [nzPageIndex]="trang()"
        [nzPageSize]="coTrang"
        [nzTotal]="tong()"
        (nzPageIndexChange)="chuyenTrang($event)"
      />
    }
  `,
  styles: `
    .tieu-de {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
    }
    .tieu-de h1 {
      margin: 0;
    }
    .tao {
      margin: 12px 0;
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
      text-align: right;
    }
    .loc {
      display: flex;
      flex-wrap: wrap;
      gap: 12px;
      margin: 12px 0;
    }
    .phan-trang {
      margin-top: 12px;
      text-align: right;
    }
  `,
})
export class QuyetDinhDanhSachPage implements OnInit {
  private readonly api = inject(QuyetDinhService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly loaiChon = LOAI;
  protected readonly trangThaiChon = TRANG_THAI;
  protected readonly tenLoai = tenLoaiQuyetDinh;
  protected readonly tenTrangThai = tenTrangThaiQuyetDinh;
  readonly coTrang = CO_TRANG;

  readonly ds = signal<QuyetDinhItem[]>([]);
  readonly tong = signal(0);
  readonly trang = signal(1);
  readonly loai = signal<LoaiQuyetDinh | null>(null);
  readonly trangThai = signal<TrangThaiQuyetDinh | null>(null);
  readonly dangTai = signal(false);
  readonly loi = signal<string | null>(null);
  readonly dangMoTao = signal(false);
  readonly dangTao = signal(false);

  readonly formTao = new FormGroup({
    soQuyetDinh: new FormControl('', {
      nonNullable: true,
      validators: [Validators.maxLength(50)],
    }),
    ngayKy: new FormControl<Date | null>(null, Validators.required),
    loaiQD: new FormControl<LoaiQuyetDinh | null>(null, Validators.required),
    nguoiKy: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(200)] }),
    ghiChu: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] }),
  });

  ngOnInit(): void {
    this.tai();
  }

  doiLoai(loai: LoaiQuyetDinh | null): void {
    this.loai.set(loai);
    this.trang.set(1);
    this.tai();
  }

  doiTrangThai(trangThai: TrangThaiQuyetDinh | null): void {
    this.trangThai.set(trangThai);
    this.trang.set(1);
    this.tai();
  }

  chuyenTrang(trang: number): void {
    this.trang.set(trang);
    this.tai();
  }

  moTaoNhap(): void {
    this.dangMoTao.update((mo) => !mo);
    this.loi.set(null);
  }

  /** Tạo quyết định NHÁP ở cơ sở đang làm việc; thành công thì mở trang chi tiết để sửa và gắn scan. */
  tao(): void {
    if (this.formTao.invalid) {
      this.formTao.markAllAsTouched();
      return;
    }
    const coSo = this.auth.coSoDangLamViec();
    const v = this.formTao.getRawValue();
    if (!coSo || !v.ngayKy || !v.loaiQD) {
      this.loi.set('Chọn cơ sở làm việc và điền đủ thông tin quyết định.');
      return;
    }
    this.dangTao.set(true);
    this.loi.set(null);
    this.api
      .quyetDinhTao({
        body: {
          coSoId: coSo.id,
          soQuyetDinh: v.soQuyetDinh.trim(),
          ngayKy: ngayIsoTuDate(v.ngayKy),
          loaiQD: v.loaiQD,
          nguoiKy: v.nguoiKy.trim() || null,
          fileScanId: null,
          ghiChu: v.ghiChu.trim() || null,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (qd) => {
          this.dangTao.set(false);
          this.message.success('Đã tạo quyết định nháp. Hãy gắn bản scan rồi ban hành.');
          this.router.navigate(['/quan-ly-pdt/quyet-dinh', qd.id]);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangTao.set(false);
        },
      });
  }

  tai(): void {
    this.dangTai.set(true);
    this.loi.set(null);
    this.api
      .quyetDinhDanhSach({
        loai: this.loai() ?? undefined,
        trangThai: this.trangThai() ?? undefined,
        page: this.trang(),
        pageSize: this.coTrang,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => {
          this.ds.set([...kq.items]);
          this.tong.set(kq.total);
          this.dangTai.set(false);
        },
        error: (e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          this.dangTai.set(false);
        },
      });
  }
}
