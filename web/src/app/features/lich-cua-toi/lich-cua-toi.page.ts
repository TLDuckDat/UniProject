import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzMessageService } from 'ng-zorro-antd/message';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { LichBaoVeItem } from '../../api/models/lich-bao-ve-item';
import { LichBaoVeService } from '../../api/services/lich-bao-ve.service';
import { AuthService } from '../../core/auth/auth.service';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';

const TEN_TRANG_THAI_LICH: Record<string, string> = {
  DuKien: 'Dự kiến',
  DaBaoVe: 'Đã bảo vệ',
  VangCoLyDo: 'Vắng có lý do',
  VangKhongLyDo: 'Vắng không lý do',
  BaoVeBu: 'Bảo vệ bù',
};

/**
 * Lịch của tôi (Phần 11.6b · B8, B10): sinh viên xem lịch bảo vệ của mình và nộp minh chứng vắng có lý do (E06);
 * giảng viên là thành viên Hội đồng xem lịch của các Hội đồng mình tham gia. Quyền và phạm vi kiểm ở server.
 */
@Component({
  selector: 'app-lich-cua-toi-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    ReactiveFormsModule,
    NzAlertModule,
    NzButtonModule,
    NzDrawerModule,
    NzTagModule,
  ],
  template: `
    <h1>Lịch của tôi</h1>

    @if (loi(); as l) {
      <nz-alert nzType="error" nzShowIcon [nzMessage]="l" />
    }

    @if (hienLichSv() && hienLichHd()) {
      <nav class="upm-subtabs" role="tablist" aria-label="Các mục lịch bảo vệ">
        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabDangXem() === 'sv'"
          [attr.aria-selected]="tabDangXem() === 'sv'"
          (click)="tabCon.set('sv')"
        >
          <span>1. Lịch bảo vệ của tôi</span>
          <span class="upm-tab-badge upm-tab-badge--calm">{{ lichSv().length }}</span>
        </button>
        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabDangXem() === 'hd'"
          [attr.aria-selected]="tabDangXem() === 'hd'"
          (click)="tabCon.set('hd')"
        >
          <span>2. Lịch các Hội đồng tôi tham gia</span>
          <span class="upm-tab-badge upm-tab-badge--calm">{{ lichHd().length }}</span>
        </button>
      </nav>
    }

    @if (hienLichSv()) {
      <div [hidden]="hienLichHd() && tabDangXem() !== 'sv'">
        <h3>Lịch bảo vệ của tôi</h3>
        <table class="bang">
          <thead>
            <tr>
              <th>Ngày</th>
              <th>Ca</th>
              <th>Phòng</th>
              <th>Hội đồng</th>
              <th>Trạng thái</th>
              <th>Thao tác</th>
            </tr>
          </thead>
          <tbody>
            @for (l of lichSv(); track l.id) {
              <tr>
                <td>{{ l.ngayBaoVe | date: 'dd/MM/yyyy' }}</td>
                <td>{{ l.ca }}</td>
                <td>{{ l.tenPhong }}</td>
                <td>{{ l.maHD }}</td>
                <td>{{ tenTrangThai(l.trangThai) }}</td>
                <td>
                  @if (l.coMinhChungChoDuyet) {
                    <nz-tag nzColor="orange">Đang chờ PĐT duyệt minh chứng</nz-tag>
                  } @else if (l.trangThai === 'DuKien') {
                    <button nz-button nzType="link" nzSize="small" (click)="moNopMinhChung(l)">
                      Nộp minh chứng vắng
                    </button>
                  }
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="6" class="trong">Bạn chưa có lịch bảo vệ.</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }

    @if (hienLichHd()) {
      <div [hidden]="hienLichSv() && tabDangXem() !== 'hd'">
        <h3>Lịch các Hội đồng tôi tham gia</h3>
        <table class="bang">
          <thead>
            <tr>
              <th>Ngày</th>
              <th>Ca</th>
              <th>MSSV</th>
              <th>Họ tên</th>
              <th>Phòng</th>
              <th>Hội đồng</th>
              <th>Trạng thái</th>
            </tr>
          </thead>
          <tbody>
            @for (l of lichHd(); track l.id) {
              <tr>
                <td>{{ l.ngayBaoVe | date: 'dd/MM/yyyy' }}</td>
                <td>{{ l.ca }}</td>
                <td>{{ l.maSV }}</td>
                <td>{{ l.hoTen }}</td>
                <td>{{ l.tenPhong }}</td>
                <td>{{ l.maHD }}</td>
                <td>{{ tenTrangThai(l.trangThai) }}</td>
              </tr>
            } @empty {
              <tr>
                <td colspan="7" class="trong">Không có Hội đồng nào đang tham gia.</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }

    <nz-drawer
      [nzVisible]="drawerNop()"
      nzTitle="Nộp minh chứng vắng"
      [nzWidth]="440"
      (nzOnClose)="drawerNop.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="hint">
          Chỉ nộp khi bạn vắng mặt có lý do. Tệp PDF hoặc DOCX. Hạn nộp theo quy định của Phòng ĐT;
          server kiểm hạn và định dạng.
        </p>
        <form [formGroup]="formNop" class="cot">
          <label>Lý do vắng <textarea rows="3" formControlName="lyDo"></textarea></label>
          <label
            >Minh chứng <input type="file" accept=".pdf,.docx" (change)="chonTep($event)"
          /></label>
        </form>
        <button nz-button nzType="primary" [disabled]="dangLuu()" (click)="luuNopMinhChung()">
          Nộp
        </button>
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .bang {
        width: 100%;
        border-collapse: collapse;
        margin-bottom: 16px;
        background: #ffffff;
        border: 1px solid #d8dde3;
      }
      .bang th {
        background: var(--utc2-gold-cream, #fcf9e3);
        border: 1px solid #ebe6c9;
        border-bottom: 1.5px solid #d8d1ae;
        padding: 10px 12px;
        text-align: left;
        font-weight: 700;
      }
      .bang td {
        border: 1px solid #e8ecf0;
        padding: 9px 12px;
        text-align: left;
      }
      .trong,
      .hint {
        color: rgba(0, 0, 0, 0.45);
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
export class LichCuaToiPage implements OnInit {
  private readonly lichApi = inject(LichBaoVeService);
  private readonly auth = inject(AuthService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly gioiHanTep = inject(GioiHanTepService);

  readonly lichSv = signal<LichBaoVeItem[]>([]);
  readonly lichHd = signal<LichBaoVeItem[]>([]);
  readonly tabCon = signal<'sv' | 'hd' | null>(null);
  readonly tabDangXem = computed<'sv' | 'hd'>(() => {
    const chon = this.tabCon();
    if (chon) return chon;
    if (this.lichHd().length > 0 && this.lichSv().length === 0) return 'hd';
    return 'sv';
  });
  readonly hienLichSv = computed(
    () =>
      this.auth.coVaiTro('SinhVien') ||
      this.lichSv().length > 0 ||
      (!this.auth.coVaiTro('GiangVien') && this.lichHd().length === 0),
  );
  readonly hienLichHd = computed(
    () =>
      this.auth.coVaiTro('GiangVien') ||
      this.lichHd().length > 0 ||
      (!this.auth.coVaiTro('SinhVien') && this.lichSv().length === 0),
  );
  readonly loi = signal<string | null>(null);
  readonly dangLuu = signal(false);
  readonly drawerNop = signal(false);
  readonly lichChon = signal<LichBaoVeItem | null>(null);
  readonly tepNop = signal<File | null>(null);
  readonly formNop = new FormGroup({
    lyDo: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(300)],
    }),
  });

  ngOnInit(): void {
    this.taiDuLieu();
  }

  tenTrangThai(ma: string): string {
    return TEN_TRANG_THAI_LICH[ma] ?? ma;
  }

  moNopMinhChung(l: LichBaoVeItem): void {
    this.lichChon.set(l);
    this.formNop.reset({ lyDo: '' });
    this.tepNop.set(null);
    this.loi.set(null);
    this.drawerNop.set(true);
  }

  chonTep(e: Event): void {
    const input = e.target as HTMLInputElement;
    const tep = input.files?.[0] ?? null;
    if (!tep) {
      this.tepNop.set(null);
      return;
    }
    // Kiểm dung lượng ngay khi chọn minh chứng (tệp khác, Phần 15.4).
    this.gioiHanTep
      .kiemFile(tep, 'TaiLieuKhac')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((loi) => {
        if (loi) {
          this.loi.set(loi);
          input.value = '';
          this.tepNop.set(null);
          return;
        }
        this.tepNop.set(tep);
      });
  }

  luuNopMinhChung(): void {
    const l = this.lichChon();
    if (!l) return;
    if (this.formNop.invalid) {
      this.loi.set('Nhập lý do vắng (tối đa 300 ký tự).');
      return;
    }
    const tep = this.tepNop();
    if (!tep) {
      this.loi.set('Chọn tệp minh chứng (PDF hoặc DOCX).');
      return;
    }
    this.dangLuu.set(true);
    this.lichApi
      .lichBaoVeNopMinhChung({
        id: l.id,
        body: { LyDo: this.formNop.getRawValue().lyDo.trim(), File: tep },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerNop.set(false);
          this.loi.set(null);
          this.message.success('Đã nộp minh chứng. Chờ Phòng Đào tạo duyệt.');
          this.taiDuLieu();
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.loi.set(thongBaoLoi(e));
        },
      });
  }

  private taiDuLieu(): void {
    this.lichApi
      .lichBaoVeCuaSv()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.lichSv.set(ds));
    this.lichApi
      .lichBaoVeCuaToi()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.lichHd.set(ds));
  }
}
