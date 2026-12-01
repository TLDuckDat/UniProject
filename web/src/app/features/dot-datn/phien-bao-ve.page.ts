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
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzMessageService } from 'ng-zorro-antd/message';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { NzSwitchModule } from 'ng-zorro-antd/switch';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import type { MoPhienKetQua } from '../../api/models/mo-phien-ket-qua';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { TepDinhKemService } from '../../api/services/tep-dinh-kem.service';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';
import { thongBaoLoi } from './hoi-dong.page';

const TEN_TRANG_THAI_HD: Record<string, string> = {
  Nhap: 'Nháp',
  DaDuyet: 'Đã có QĐ',
  DaMoPhien: 'Đang mở phiên',
  DaChot: 'Đã chốt',
};

const TEN_TRANG_THAI_LICH: Record<string, string> = {
  DuKien: 'Dự kiến',
  DaBaoVe: 'Đã bảo vệ',
  VangCoLyDo: 'Vắng có lý do',
  VangKhongLyDo: 'Vắng không lý do',
  BaoVeBu: 'Bảo vệ bù',
};

/**
 * Phiên bảo vệ (Phần 11.6b · B6, B7, B9): mở phiên Hội đồng (E02, E08 từ server), ghi vắng (E06 có minh chứng, E07),
 * PĐT/Giáo vụ duyệt minh chứng vắng SV đã nộp. Mọi kiểm tra là của server; giao diện chỉ hiển thị lỗi trả về.
 */
@Component({
  selector: 'app-phien-bao-ve-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzDrawerModule,
    NzSelectModule,
    NzSwitchModule,
    NzTagModule,
    HuongDanNoteComponent,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Phiên bảo vệ</nz-breadcrumb-item>
    </nz-breadcrumb>

    <h1>Phiên bảo vệ</h1>

    <app-huong-dan-note muc="phien-bao-ve" />

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    <h3>Hội đồng trong đợt</h3>
    <table class="bang">
      <thead>
        <tr>
          <th>Mã HĐ</th>
          <th>Tên Hội đồng</th>
          <th>Trạng thái</th>
          <th>Thao tác</th>
        </tr>
      </thead>
      <tbody>
        @for (h of dsHd(); track h.id) {
          <tr [class.chon]="hdChon()?.id === h.id">
            <td>{{ h.maHD }}</td>
            <td>{{ h.tenHD }}</td>
            <td>{{ tenTrangThaiHd(h.trangThai) }}</td>
            <td class="thao-tac">
              <button nz-button nzType="link" (click)="chonHd(h)">Xem lịch</button>
              @if (h.trangThai === 'DaDuyet') {
                <button nz-button nzType="primary" nzSize="small" (click)="moMoPhien(h)">
                  Mở phiên
                </button>
              }
            </td>
          </tr>
        } @empty {
          <tr>
            <td colspan="4" class="trong">Chưa có Hội đồng nào trong đợt.</td>
          </tr>
        }
      </tbody>
    </table>

    @if (ketQuaMoPhien(); as kq) {
      <nz-alert
        nzType="success"
        nzShowIcon
        [nzMessage]="'Đã mở phiên ' + kq.hoiDong.maHD + ': ' + kq.sinhVien.length + ' sinh viên'"
      />
    }

    @if (hdChon(); as hd) {
      <h3>Lịch của {{ hd.maHD }} · {{ tenTrangThaiHd(hd.trangThai) }}</h3>
      <table class="bang">
        <thead>
          <tr>
            <th>MSSV</th>
            <th>Họ tên</th>
            <th>Ngày</th>
            <th>Ca</th>
            <th>Phòng</th>
            <th>Trạng thái</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          @for (l of lichCuaHd(); track l.id) {
            <tr>
              <td>{{ l.maSV }}</td>
              <td>{{ l.hoTen }}</td>
              <td>{{ l.ngayBaoVe | date: 'dd/MM/yyyy' }}</td>
              <td>{{ l.ca }}</td>
              <td>{{ l.tenPhong }}</td>
              <td>
                {{ tenTrangThaiLich(l.trangThai) }}
                @if (l.coMinhChungChoDuyet) {
                  <nz-tag nzColor="orange">Chờ duyệt minh chứng</nz-tag>
                }
              </td>
              <td class="thao-tac">
                @if (
                  hd.trangThai === 'DaMoPhien' && l.trangThai === 'DuKien' && !l.coMinhChungChoDuyet
                ) {
                  <button nz-button nzType="link" nzSize="small" (click)="moGhiVang(l)">
                    Ghi vắng
                  </button>
                }
                @if (l.coMinhChungChoDuyet) {
                  <button nz-button nzType="link" nzSize="small" (click)="moDuyet(l)">
                    Duyệt minh chứng
                  </button>
                }
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="7" class="trong">Hội đồng này chưa có lịch.</td>
            </tr>
          }
        </tbody>
      </table>
    }

    <nz-drawer
      [nzVisible]="drawerMoPhien()"
      nzTitle="Mở phiên Hội đồng"
      [nzWidth]="460"
      (nzOnClose)="drawerMoPhien.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Đánh dấu thành viên có mặt. Hệ thống kiểm đủ chủ tịch, thư ký, số ủy viên tối thiểu và
          điều kiện trực tuyến.
        </p>
        <form [formGroup]="formMoPhien">
          <div formArrayName="thamDu">
            @for (tv of thamDu.controls; track $index; let i = $index) {
              <div [formGroupName]="i" class="dong">
                <span class="ten-tv">{{ tenThanhVien(tv.controls.thanhVienId.value) }}</span>
                <nz-switch
                  formControlName="coMat"
                  nzCheckedChildren="Có mặt"
                  nzUnCheckedChildren="Vắng"
                />
              </div>
            }
          </div>
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuMoPhien()">
          Mở phiên
        </button>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerVang()"
      nzTitle="Ghi vắng"
      [nzWidth]="440"
      (nzOnClose)="drawerVang.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form [formGroup]="formVang" class="cot">
          <nz-select formControlName="coLyDo" style="width: 100%">
            <nz-option [nzValue]="true" nzLabel="Vắng có lý do · cần minh chứng" />
            <nz-option [nzValue]="false" nzLabel="Vắng không lý do · điểm bảo vệ 0" />
          </nz-select>
          @if (formVang.controls.coLyDo.value) {
            <label>Lý do <textarea rows="3" formControlName="lyDo"></textarea></label>
            <label
              >Minh chứng · PDF hoặc DOCX
              <input type="file" accept=".pdf,.docx" (change)="chonTepVang($event)"
            /></label>
          }
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuGhiVang()">
          Lưu
        </button>
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="drawerDuyet()"
      nzTitle="Duyệt minh chứng vắng"
      [nzWidth]="440"
      (nzOnClose)="drawerDuyet.set(false)"
    >
      <ng-container *nzDrawerContent>
        @if (lichChon(); as l) {
          <p class="hint">
            {{ l.maSV }} – {{ l.hoTen }}. Đồng ý: chuyển sang bảo vệ bù. Từ chối: giữ vắng không lý
            do.
          </p>
        }
        <form [formGroup]="formDuyet" class="cot">
          <nz-select formControlName="dongY" style="width: 100%">
            <nz-option [nzValue]="true" nzLabel="Đồng ý minh chứng" />
            <nz-option [nzValue]="false" nzLabel="Từ chối minh chứng" />
          </nz-select>
          @if (!formDuyet.controls.dongY.value) {
            <label>Lý do từ chối <textarea rows="3" formControlName="lyDo"></textarea></label>
          }
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuDuyet()">Lưu</button>
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .bang {
        width: 100%;
        border-collapse: collapse;
        margin-bottom: 16px;
      }
      .bang th,
      .bang td {
        border: 1px solid #e5e5e5;
        padding: 6px 8px;
        text-align: left;
      }
      .bang tr.chon {
        background: #e6f4ff;
      }
      .thao-tac {
        white-space: nowrap;
      }
      .trong,
      .hint {
        color: rgba(0, 0, 0, 0.45);
      }
      .dong {
        margin-bottom: 8px;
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
export class PhienBaoVePage implements OnInit {
  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  private readonly hdApi = inject(HoiDongService);
  private readonly lichApi = inject(LichBaoVeService);
  private readonly tepApi = inject(TepDinhKemService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly gioiHanTep = inject(GioiHanTepService);

  readonly dsHd = signal<HoiDongItem[]>([]);
  readonly lichDot = signal<LichBaoVeItem[]>([]);
  readonly hdChon = signal<HoiDongItem | null>(null);
  readonly lichChon = signal<LichBaoVeItem | null>(null);
  readonly loi = signal<string | null>(null);
  readonly dangLuu = signal(false);
  readonly ketQuaMoPhien = signal<MoPhienKetQua | null>(null);
  readonly drawerMoPhien = signal(false);
  readonly drawerVang = signal(false);
  readonly drawerDuyet = signal(false);
  readonly fileVang = signal<File | null>(null);

  readonly lichCuaHd = computed(() => {
    const hd = this.hdChon();
    return hd ? this.lichDot().filter((l) => l.hoiDongId === hd.id) : [];
  });

  readonly formMoPhien = new FormGroup({
    thamDu: new FormArray<
      FormGroup<{ thanhVienId: FormControl<number>; coMat: FormControl<boolean> }>
    >([]),
  });
  readonly formVang = new FormGroup({
    coLyDo: new FormControl(true, { nonNullable: true }),
    lyDo: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] }),
  });
  readonly formDuyet = new FormGroup({
    dongY: new FormControl(true, { nonNullable: true }),
    lyDo: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] }),
  });

  get thamDu(): FormArray<
    FormGroup<{ thanhVienId: FormControl<number>; coMat: FormControl<boolean> }>
  > {
    return this.formMoPhien.controls.thamDu;
  }

  ngOnInit(): void {
    this.taiDuLieu();
  }

  tenTrangThaiHd(ma: string): string {
    return TEN_TRANG_THAI_HD[ma] ?? ma;
  }

  tenTrangThaiLich(ma: string): string {
    return TEN_TRANG_THAI_LICH[ma] ?? ma;
  }

  tenThanhVien(thanhVienId: number): string {
    for (const h of this.dsHd()) {
      const tv = h.thanhViens.find((x) => x.id === thanhVienId);
      if (tv) return `${tv.hoTen} (${tv.chucDanh})`;
    }
    return `Thành viên ${thanhVienId}`;
  }

  chonHd(h: HoiDongItem): void {
    this.hdChon.set(h);
    this.ketQuaMoPhien.set(null);
  }

  moMoPhien(h: HoiDongItem): void {
    this.chonHd(h);
    this.thamDu.clear();
    for (const tv of h.thanhViens.filter((x) => x.dangHieuLuc)) {
      this.thamDu.push(
        new FormGroup({
          thanhVienId: new FormControl(tv.id, { nonNullable: true }),
          coMat: new FormControl(tv.coMat, { nonNullable: true }),
        }),
      );
    }
    this.loi.set(null);
    this.drawerMoPhien.set(true);
  }

  luuMoPhien(): void {
    const hd = this.hdChon();
    if (!hd) return;
    const body = {
      thamDu: this.thamDu.controls.map((g) => ({
        thanhVienId: g.controls.thanhVienId.value,
        coMat: g.controls.coMat.value,
      })),
    };
    this.dangLuu.set(true);
    this.hdApi
      .hoiDongMoPhien({ id: hd.id, body })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (kq) => {
          this.dangLuu.set(false);
          this.ketQuaMoPhien.set(kq);
          this.drawerMoPhien.set(false);
          this.loi.set(null);
          this.message.success('Đã mở phiên Hội đồng.');
          this.taiDuLieu();
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  moGhiVang(l: LichBaoVeItem): void {
    this.lichChon.set(l);
    this.formVang.reset({ coLyDo: true, lyDo: '' });
    this.fileVang.set(null);
    this.loi.set(null);
    this.drawerVang.set(true);
  }

  chonTepVang(e: Event): void {
    const input = e.target as HTMLInputElement;
    const tep = input.files?.[0] ?? null;
    if (!tep) {
      this.fileVang.set(null);
      return;
    }
    // Kiểm dung lượng ngay khi chọn (Phần 15.4): vượt giới hạn tệp khác thì không giữ tệp.
    this.gioiHanTep
      .kiemFile(tep, 'TaiLieuKhac')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((loi) => {
        if (loi) {
          this.loi.set(loi);
          input.value = '';
          this.fileVang.set(null);
          return;
        }
        this.fileVang.set(tep);
      });
  }

  luuGhiVang(): void {
    const l = this.lichChon();
    if (!l) return;
    const v = this.formVang.getRawValue();
    if (v.coLyDo && !v.lyDo.trim()) {
      this.loi.set('Nhập lý do vắng có lý do.');
      return;
    }
    if (!v.coLyDo) {
      this.guiGhiVang(l.id, { coLyDo: false });
      return;
    }
    const tep = this.fileVang();
    if (!tep) {
      this.loi.set('Chọn tệp minh chứng (PDF hoặc DOCX).');
      return;
    }
    this.dangLuu.set(true);
    this.tepApi
      .tepTaiLen({ body: { File: tep } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tepKq) =>
          this.guiGhiVang(l.id, { coLyDo: true, lyDo: v.lyDo.trim(), minhChungTepId: tepKq.tepId }),
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  private guiGhiVang(
    lichId: number,
    body: { coLyDo: boolean; lyDo?: string | null; minhChungTepId?: number | null },
  ): void {
    this.dangLuu.set(true);
    this.lichApi
      .lichBaoVeGhiVang({ id: lichId, body })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerVang.set(false);
          this.loi.set(null);
          this.message.success('Đã ghi vắng.');
          this.taiDuLieu();
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  moDuyet(l: LichBaoVeItem): void {
    this.lichChon.set(l);
    this.formDuyet.reset({ dongY: true, lyDo: '' });
    this.loi.set(null);
    this.drawerDuyet.set(true);
  }

  luuDuyet(): void {
    const l = this.lichChon();
    if (!l) return;
    const v = this.formDuyet.getRawValue();
    if (!v.dongY && !v.lyDo.trim()) {
      this.loi.set('Nhập lý do khi từ chối minh chứng.');
      return;
    }
    this.dangLuu.set(true);
    this.lichApi
      .lichBaoVeDuyetMinhChung({
        id: l.id,
        body: { dongY: v.dongY, lyDo: v.dongY ? null : v.lyDo.trim() },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerDuyet.set(false);
          this.loi.set(null);
          this.message.success('Đã ghi nhận quyết định về minh chứng.');
          this.taiDuLieu();
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  private taiDuLieu(): void {
    this.hdApi
      .hoiDongDanhSach({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => {
        this.dsHd.set(ds);
        const hd = this.hdChon();
        if (hd) this.hdChon.set(ds.find((x) => x.id === hd.id) ?? null);
      });
    this.lichApi
      .lichBaoVeDanhSach({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.lichDot.set(ds));
  }
}
