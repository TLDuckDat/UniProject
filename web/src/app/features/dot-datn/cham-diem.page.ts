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
import { DatePipe, DecimalPipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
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
import { NzSwitchModule } from 'ng-zorro-antd/switch';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, of } from 'rxjs';

import type { BienBanItem } from '../../api/models/bien-ban-item';
import type { ChotDiemKetQua } from '../../api/models/chot-diem-ket-qua';
import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import type { PhieuDiemItem } from '../../api/models/phieu-diem-item';
import type { TinhTrangPhieuItem } from '../../api/models/tinh-trang-phieu-item';
import { BienBanService } from '../../api/services/bien-ban.service';
import { ChamDiemService } from '../../api/services/cham-diem.service';
import { ChotDiemService } from '../../api/services/chot-diem.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { SuaDiemService } from '../../api/services/sua-diem.service';
import { Quyen } from '../../core/auth/quyen';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { BangDiemExcelService, luuTepVeMay } from './bang-diem-excel.service';
import { thongBaoLoi } from './hoi-dong.page';

const TEN_TRANG_THAI_HD: Record<string, string> = {
  Nhap: 'Nháp',
  DaDuyet: 'Đã có QĐ',
  DaMoPhien: 'Đang mở phiên',
  DaChot: 'Đã chốt',
};

const TEN_CHUC_DANH: Record<string, string> = {
  ChuTich: 'Chủ tịch',
  ThuKy: 'Thư ký',
  UyVien: 'Ủy viên',
};

/**
 * Chấm điểm bảo vệ (Phần 12.8): thành viên có mặt nhập và nộp phiếu; Thư ký nhập hộ (E11) và lập biên bản;
 * Chủ tịch xác nhận chênh lệch (E10); PĐT chốt điểm và sửa điểm sau chốt (F06). Mọi kiểm tra là của server.
 */
@Component({
  selector: 'app-cham-diem-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzDrawerModule,
    NzInputNumberModule,
    NzSelectModule,
    NzSwitchModule,
    NzTagModule,
    CoQuyenDirective,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Chấm điểm bảo vệ</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Chấm điểm bảo vệ</h1>
    <div class="xuat">
      <button *coQuyen="quyen.DotQuanLy" nz-button (click)="xuatExcel()">
        Xuất bảng điểm đợt (Excel)
      </button>
    </div>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    <div class="chon">
      <nz-select
        [ngModel]="hdChon()?.id ?? null"
        (ngModelChange)="chonHd($event)"
        nzPlaceHolder="Chọn Hội đồng"
        style="min-width: 320px"
      >
        @for (h of dsHd(); track h.id) {
          <nz-option
            [nzValue]="h.id"
            [nzLabel]="h.maHD + ' – ' + h.tenHD + ' (' + tenTrangThaiHd(h.trangThai) + ')'"
          />
        }
      </nz-select>
      @if (hdChon(); as hd) {
        @if (hd.trangThai === 'DaMoPhien') {
          <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="chotHd()">
            Chốt điểm Hội đồng
          </button>
        }
      }
    </div>

    @if (ketQuaChot(); as kq) {
      <nz-alert
        nzType="success"
        nzShowIcon
        [nzMessage]="'Đã chốt ' + kq.sinhVien.length + ' sinh viên.'"
      />
      <table class="bang">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Điểm quá trình</th>
            <th>Điểm bảo vệ</th>
            <th>Điểm ĐATN</th>
            <th>Chữ</th>
            <th>Hệ 4</th>
            <th>Kết quả</th>
          </tr>
        </thead>
        <tbody>
          @for (s of kq.sinhVien; track s.svTrongDotId) {
            <tr>
              <td>{{ s.maSV }}</td>
              <td>{{ s.diemQuaTrinh | number: '1.1-1' : 'vi' }}</td>
              <td>{{ s.diemBaoVe | number: '1.1-1' : 'vi' }}</td>
              <td>{{ s.diemDATN | number: '1.1-1' : 'vi' }}</td>
              <td>{{ s.diemChu }}</td>
              <td>{{ s.diemHe4 | number: '1.2-2' : 'vi' }}</td>
              <td>
                <nz-tag [nzColor]="s.dat ? 'green' : 'red'">{{
                  s.dat ? 'Đạt' : 'Không đạt'
                }}</nz-tag>
                <button
                  nz-button
                  nzType="link"
                  nzSize="small"
                  (click)="moSua(s.svTrongDotId, s.maSV)"
                >
                  Sửa điểm (PĐT)
                </button>
              </td>
            </tr>
          }
        </tbody>
      </table>
    }

    @if (hdChon(); as hd) {
      <h3>Buổi bảo vệ của {{ hd.maHD }}</h3>
      <table class="bang">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Họ tên</th>
            <th>Ngày</th>
            <th>Ca</th>
            <th>Phòng</th>
            <th>Trạng thái</th>
            <th>Phiếu đã nộp</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          @for (l of lichHd(); track l.id) {
            <tr>
              <td>{{ l.maSV }}</td>
              <td>{{ l.hoTen }}</td>
              <td>{{ l.ngayBaoVe | date: 'dd/MM/yyyy' }}</td>
              <td>{{ l.ca }}</td>
              <td>{{ l.tenPhong }}</td>
              <td>{{ l.trangThai }}</td>
              <td>
                {{ tinhTrang()[l.id]?.soDaNop ?? '–' }} /
                {{ tinhTrang()[l.id]?.soThanhVienCoMat ?? '–' }}
              </td>
              <td class="thao-tac">
                @if (hd.trangThai === 'DaMoPhien') {
                  <button nz-button nzType="link" nzSize="small" (click)="moPhieu(l)">
                    Phiếu của tôi
                  </button>
                  <button nz-button nzType="link" nzSize="small" (click)="moNhapHo(l)">
                    Nhập hộ (Thư ký)
                  </button>
                }
                <button nz-button nzType="link" nzSize="small" (click)="moBienBan(l)">
                  Biên bản
                </button>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="8" class="trong">Hội đồng này chưa có buổi bảo vệ.</td>
            </tr>
          }
        </tbody>
      </table>
    }

    <nz-drawer
      [nzVisible]="drawerPhieu()"
      nzTitle="Phiếu điểm của tôi"
      [nzWidth]="440"
      (nzOnClose)="drawerPhieu.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Điểm 0–10, tối đa một chữ số thập phân. Nhận xét bắt buộc khi nộp (E09). Đã nộp thì khóa.
        </p>
        @if (phieuCt()?.daNop) {
          <nz-alert nzType="info" nzShowIcon nzMessage="Phiếu đã nộp, không sửa được." />
        }
        <form [formGroup]="formPhieu" class="cot">
          <label
            >Điểm
            <nz-input-number
              formControlName="diem"
              [nzMin]="0"
              [nzMax]="10"
              [nzPrecision]="1"
              [nzStep]="0.1"
          /></label>
          <label>Nhận xét <textarea rows="4" formControlName="nhanXet"></textarea></label>
          <div class="e09">
            <nz-switch formControlName="svKhongGiaiTrinhDuoc" />
            <span>SV không giải trình được số liệu</span>
          </div>
          <p class="hint">
            Nhận xét bắt buộc khi nộp nếu điểm dưới ngưỡng đạt, hoặc khi đánh cờ này.
          </p>
        </form>
        <button nz-button [disabled]="dangLuu() || phieuCt()?.daNop" (click)="luuPhieu(false)">
          Lưu nháp
        </button>
        <button
          nz-button
          nzType="primary"
          [disabled]="dangLuu() || phieuCt()?.daNop"
          (click)="luuPhieu(true)"
        >
          Nộp phiếu
        </button>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerNhapHo()"
      nzTitle="Thư ký nhập hộ (E11)"
      [nzWidth]="440"
      (nzOnClose)="drawerNhapHo.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Chỉ nhập hộ cho thành viên có mặt chưa nộp phiếu. Phiếu được đánh dấu "nhập hộ".
        </p>
        <form [formGroup]="formNhapHo" class="cot">
          <label
            >Thành viên
            <nz-select formControlName="thanhVienId" style="width: 100%">
              @for (tv of thanhVienCoMat(); track tv.id) {
                <nz-option
                  [nzValue]="tv.id"
                  [nzLabel]="tv.hoTen + ' – ' + tenChucDanh(tv.chucDanh)"
                />
              }
            </nz-select>
          </label>
          <label
            >Điểm
            <nz-input-number
              formControlName="diem"
              [nzMin]="0"
              [nzMax]="10"
              [nzPrecision]="1"
              [nzStep]="0.1"
          /></label>
          <label>Nhận xét <textarea rows="3" formControlName="nhanXet"></textarea></label>
          <div class="e09">
            <nz-switch formControlName="svKhongGiaiTrinhDuoc" />
            <span>SV không giải trình được số liệu</span>
          </div>
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuNhapHo()">
          Nhập hộ và nộp
        </button>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerBienBan()"
      nzTitle="Biên bản buổi bảo vệ"
      [nzWidth]="480"
      (nzOnClose)="drawerBienBan.set(false)"
    >
      <ng-container *nzDrawerContent>
        @if (bienBanCt(); as bb) {
          <p>
            Chênh lệch điểm lớn nhất:
            <strong>{{ bb.chenhLechMax | number: '1.1-1' : 'vi' }}</strong> (ngưỡng
            {{ bb.nguongChenhLech | number: '1.1-1' : 'vi' }}).
          </p>
          @if (bb.canChuTichXacNhan) {
            <nz-alert
              nzType="warning"
              nzShowIcon
              [nzMessage]="
                bb.chuTichXacNhan
                  ? 'Chủ tịch đã xác nhận chênh lệch (E10).'
                  : 'Chênh lệch từ ngưỡng: Chủ tịch cần xác nhận trước khi chốt (E10).'
              "
            />
          }
        }
        <form [formGroup]="formBienBan" class="cot">
          <label>Nội dung biên bản <textarea rows="5" formControlName="noiDung"></textarea></label>
        </form>
        <button nz-button [disabled]="dangLuu()" (click)="luuBienBan()">
          Lưu biên bản (Thư ký)
        </button>
        <button
          nz-button
          nzType="primary"
          [disabled]="dangLuu() || !bienBanCt()"
          (click)="xacNhanBienBan()"
        >
          Chủ tịch xác nhận
        </button>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerSua()"
      nzTitle="Sửa điểm sau chốt (F06)"
      [nzWidth]="440"
      (nzOnClose)="drawerSua.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">Bắt buộc số quyết định và lý do. Không được làm đổi đạt/không đạt.</p>
        <form [formGroup]="formSua" class="cot">
          <label>Số quyết định <input formControlName="soQuyetDinh" /></label>
          <label>Ngày ký <input type="date" formControlName="ngayKy" /></label>
          <label>Lý do sửa <textarea rows="3" formControlName="lyDo"></textarea></label>
          <label
            >Điểm bảo vệ mới (để trống nếu không đổi)
            <nz-input-number
              formControlName="diemBaoVe"
              [nzMin]="0"
              [nzMax]="10"
              [nzPrecision]="1"
              [nzStep]="0.1"
          /></label>
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuSua()">
          Lưu sửa điểm
        </button>
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .chon {
        display: flex;
        gap: 8px;
        align-items: center;
        flex-wrap: wrap;
        margin: 12px 0;
      }
      .bang {
        width: 100%;
        border-collapse: collapse;
        margin: 12px 0;
      }
      .bang th,
      .bang td {
        border: 1px solid #e5e5e5;
        padding: 6px 8px;
        text-align: left;
      }
      .thao-tac {
        white-space: nowrap;
      }
      .trong,
      .hint {
        color: rgba(0, 0, 0, 0.45);
      }
      .e09 {
        display: flex;
        align-items: center;
        gap: 8px;
      }
      .xuat {
        display: flex;
        justify-content: flex-end;
        margin-bottom: 8px;
      }
      /* Máy tính bảng và màn hình hẹp: thanh chọn Hội đồng xuống dòng, các ô chiếm đủ chiều rộng. */
      @media (max-width: 1024px) {
        .chon {
          flex-wrap: wrap;
        }
        .chon nz-select {
          min-width: 100% !important;
          width: 100%;
        }
      }
      @media (max-width: 600px) {
        .xuat {
          justify-content: stretch;
        }
        .xuat button {
          width: 100%;
        }
      }
      .cot {
        display: grid;
        gap: 12px;
        margin-bottom: 16px;
      }
      textarea {
        width: 100%;
      }
    `,
  ],
})
export class ChamDiemPage implements OnInit {
  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  private readonly hdApi = inject(HoiDongService);
  private readonly lichApi = inject(LichBaoVeService);
  private readonly chamApi = inject(ChamDiemService);
  private readonly bbApi = inject(BienBanService);
  private readonly chotApi = inject(ChotDiemService);
  private readonly suaApi = inject(SuaDiemService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  readonly dsHd = signal<HoiDongItem[]>([]);
  readonly hdChon = signal<HoiDongItem | null>(null);
  readonly lichDot = signal<LichBaoVeItem[]>([]);
  readonly lichChon = signal<LichBaoVeItem | null>(null);
  readonly tinhTrang = signal<Record<number, TinhTrangPhieuItem>>({});
  readonly phieuCt = signal<PhieuDiemItem | null>(null);
  readonly bienBanCt = signal<BienBanItem | null>(null);
  readonly ketQuaChot = signal<ChotDiemKetQua | null>(null);
  readonly svSua = signal<{ id: number; maSV: string } | null>(null);
  readonly loi = signal<string | null>(null);
  protected readonly quyen = Quyen;
  private readonly excelApi = inject(BangDiemExcelService);

  /** Tải bảng điểm đợt (.xlsx) của đợt đang mở. Server kiểm phạm vi; lỗi nghiệp vụ hiển thị nguyên văn. */
  xuatExcel(): void {
    this.loi.set(null);
    this.excelApi
      .taiBangDiemDot(this.id())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tep) => luuTepVeMay(tep),
        error: (e: unknown) => this.loi.set(thongBaoLoi(e)),
      });
  }
  readonly dangLuu = signal(false);
  readonly drawerPhieu = signal(false);
  readonly drawerNhapHo = signal(false);
  readonly drawerBienBan = signal(false);
  readonly drawerSua = signal(false);

  readonly lichHd = computed(() => {
    const hd = this.hdChon();
    return hd ? this.lichDot().filter((l) => l.hoiDongId === hd.id) : [];
  });
  readonly thanhVienCoMat = computed(() =>
    (this.hdChon()?.thanhViens ?? []).filter((t) => t.dangHieuLuc && t.coMat),
  );

  readonly formPhieu = new FormGroup({
    diem: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0),
      Validators.max(10),
    ]),
    nhanXet: new FormControl('', { nonNullable: true }),
    svKhongGiaiTrinhDuoc: new FormControl(false, { nonNullable: true }),
  });
  readonly formNhapHo = new FormGroup({
    thanhVienId: new FormControl<number | null>(null, [Validators.required]),
    diem: new FormControl<number | null>(null, [
      Validators.required,
      Validators.min(0),
      Validators.max(10),
    ]),
    // E09: nhận xét bắt buộc khi điểm dưới ngưỡng hoặc có cờ; server kiểm và trả lỗi nghiệp vụ.
    nhanXet: new FormControl('', { nonNullable: true }),
    svKhongGiaiTrinhDuoc: new FormControl(false, { nonNullable: true }),
  });
  readonly formBienBan = new FormGroup({
    noiDung: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });
  readonly formSua = new FormGroup({
    soQuyetDinh: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    ngayKy: new FormControl(new Date().toISOString().slice(0, 10), {
      nonNullable: true,
      validators: [Validators.required],
    }),
    lyDo: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    diemBaoVe: new FormControl<number | null>(null),
  });

  ngOnInit(): void {
    this.hdApi
      .hoiDongDanhSach({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.dsHd.set(ds));
  }

  tenTrangThaiHd(ma: string): string {
    return TEN_TRANG_THAI_HD[ma] ?? ma;
  }

  tenChucDanh(ma: string): string {
    return TEN_CHUC_DANH[ma] ?? ma;
  }

  chonHd(hdId: number | null): void {
    const hd = this.dsHd().find((h) => h.id === hdId) ?? null;
    this.hdChon.set(hd);
    this.ketQuaChot.set(null);
    this.loi.set(null);
    if (hd) this.taiLich();
  }

  private taiLich(): void {
    this.lichApi
      .lichBaoVeDanhSach({ dotId: this.id() })
      .pipe(
        catchError(() => of([] as LichBaoVeItem[])),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((ds) => {
        this.lichDot.set(ds);
        this.taiTinhTrang(ds.filter((l) => l.hoiDongId === this.hdChon()?.id));
      });
  }

  private taiTinhTrang(lichs: LichBaoVeItem[]): void {
    for (const l of lichs) {
      this.chamApi
        .phieuTinhTrang({ id: l.id })
        .pipe(
          catchError(() => of(null)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((tt) => {
          if (tt) this.tinhTrang.update((m) => ({ ...m, [l.id]: tt }));
        });
    }
  }

  moPhieu(l: LichBaoVeItem): void {
    this.lichChon.set(l);
    this.loi.set(null);
    this.chamApi
      .phieuCuaToi({ id: l.id })
      .pipe(
        catchError((e: unknown) => {
          this.loi.set(thongBaoLoi(e));
          return of(null);
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((p) => {
        this.phieuCt.set(p);
        this.formPhieu.reset({
          diem: p?.diem ?? null,
          nhanXet: p?.nhanXet ?? '',
          svKhongGiaiTrinhDuoc: p?.svKhongGiaiTrinhDuoc ?? false,
        });
        this.drawerPhieu.set(true);
      });
  }

  luuPhieu(nop: boolean): void {
    const l = this.lichChon();
    if (!l) return;
    const v = this.formPhieu.getRawValue();
    if (v.diem === null) {
      this.loi.set('Nhập điểm trước khi lưu.');
      return;
    }
    this.dangLuu.set(true);
    this.chamApi
      .phieuLuu({
        id: l.id,
        body: {
          diem: v.diem,
          nhanXet: v.nhanXet.trim() || null,
          svKhongGiaiTrinhDuoc: v.svKhongGiaiTrinhDuoc,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (p) => {
          this.phieuCt.set(p);
          if (!nop) {
            this.dangLuu.set(false);
            this.message.success('Đã lưu nháp phiếu.');
            return;
          }
          this.chamApi
            .phieuNop({ id: l.id })
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe({
              next: (np) => {
                this.dangLuu.set(false);
                this.phieuCt.set(np);
                this.drawerPhieu.set(false);
                this.loi.set(null);
                this.message.success('Đã nộp phiếu.');
                this.taiTinhTrang([l]);
              },
              error: (e: unknown) => {
                this.dangLuu.set(false);
                this.loi.set(thongBaoLoi(e));
              },
            });
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  moNhapHo(l: LichBaoVeItem): void {
    this.lichChon.set(l);
    this.formNhapHo.reset({
      thanhVienId: null,
      diem: null,
      nhanXet: '',
      svKhongGiaiTrinhDuoc: false,
    });
    this.loi.set(null);
    this.drawerNhapHo.set(true);
  }

  luuNhapHo(): void {
    const l = this.lichChon();
    if (!l || this.formNhapHo.invalid) {
      this.loi.set('Chọn thành viên, nhập điểm và nhận xét.');
      return;
    }
    const v = this.formNhapHo.getRawValue();
    this.dangLuu.set(true);
    this.chamApi
      .phieuNhapHo({
        id: l.id,
        thanhVienId: v.thanhVienId ?? 0,
        body: {
          diem: v.diem ?? 0,
          nhanXet: v.nhanXet.trim() || null,
          svKhongGiaiTrinhDuoc: v.svKhongGiaiTrinhDuoc,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerNhapHo.set(false);
          this.loi.set(null);
          this.message.success('Đã nhập hộ phiếu.');
          this.taiTinhTrang([l]);
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  moBienBan(l: LichBaoVeItem): void {
    this.lichChon.set(l);
    this.loi.set(null);
    this.bbApi
      .bienBanLay({ id: l.id })
      .pipe(
        catchError(() => of(null)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((bb) => {
        this.bienBanCt.set(bb);
        this.formBienBan.reset({ noiDung: bb?.noiDung ?? '' });
        this.drawerBienBan.set(true);
      });
  }

  luuBienBan(): void {
    const l = this.lichChon();
    if (!l || this.formBienBan.invalid) {
      this.loi.set('Biên bản cần có nội dung.');
      return;
    }
    this.dangLuu.set(true);
    this.bbApi
      .bienBanLap({ id: l.id, body: { noiDung: this.formBienBan.getRawValue().noiDung } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bb) => {
          this.dangLuu.set(false);
          this.bienBanCt.set(bb);
          this.loi.set(null);
          this.message.success('Đã lưu biên bản.');
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  xacNhanBienBan(): void {
    const l = this.lichChon();
    if (!l) return;
    this.dangLuu.set(true);
    this.bbApi
      .bienBanXacNhan({ id: l.id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bb) => {
          this.dangLuu.set(false);
          this.bienBanCt.set(bb);
          this.message.success('Chủ tịch đã xác nhận biên bản.');
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  chotHd(): void {
    const hd = this.hdChon();
    if (!hd) return;
    this.dangLuu.set(true);
    this.loi.set(null);
    this.chotApi
      .hoiDongChotDiem({ id: hd.id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => {
          this.dangLuu.set(false);
          this.ketQuaChot.set(kq);
          this.message.success('Đã chốt điểm Hội đồng.');
          this.hdApi
            .hoiDongDanhSach({ dotId: this.id() })
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe((ds) => {
              this.dsHd.set(ds);
              this.hdChon.set(ds.find((h) => h.id === hd.id) ?? null);
            });
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  moSua(svTrongDotId: number, maSV: string): void {
    this.svSua.set({ id: svTrongDotId, maSV });
    this.formSua.reset({
      soQuyetDinh: '',
      ngayKy: new Date().toISOString().slice(0, 10),
      lyDo: '',
      diemBaoVe: null,
    });
    this.loi.set(null);
    this.drawerSua.set(true);
  }

  luuSua(): void {
    const sv = this.svSua();
    if (!sv || this.formSua.invalid) {
      this.loi.set('Nhập số quyết định, ngày ký và lý do.');
      return;
    }
    const v = this.formSua.getRawValue();
    this.dangLuu.set(true);
    this.suaApi
      .diemSuaSauChot({
        dotId: this.id(),
        svTrongDotId: sv.id,
        body: {
          soQuyetDinh: v.soQuyetDinh.trim(),
          ngayKy: v.ngayKy,
          lyDo: v.lyDo.trim(),
          diemBaoVe: v.diemBaoVe,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerSua.set(false);
          this.loi.set(null);
          this.message.success(`Đã sửa điểm sinh viên ${sv.maSV} (QĐ sửa điểm).`);
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }
}
