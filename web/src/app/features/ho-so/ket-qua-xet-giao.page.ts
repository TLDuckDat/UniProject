import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzEmptyModule } from 'ng-zorro-antd/empty';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzSpinModule } from 'ng-zorro-antd/spin';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { NzTimelineModule } from 'ng-zorro-antd/timeline';

import type { HoSoCuaToiDongThoiGianItem } from '../../api/models/ho-so-cua-toi-dong-thoi-gian-item';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { HoSoDongThoiGianSuKien } from '../../api/models/ho-so-dong-thoi-gian-su-kien';
import type { LoaiDon } from '../../api/models/loai-don';
import { HoSoCuaToiService } from '../../api/services/ho-so-cua-toi.service';
import { SnapshotXetGiaoComponent } from '../../shared/components/snapshot-xet-giao/snapshot-xet-giao.component';
import { TrangThaiTagComponent } from '../../shared/components/trang-thai-tag/trang-thai-tag.component';
import { nhanTrangThaiDon } from '../dot-datn/dot-datn-nhan';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import { tenLoaiDon } from '../quan-ly-pdt/quan-ly-pdt.helpers';
import { nhanLoaiBan } from '../quyen/quyen-nhan';

import { DangKyLamLaiComponent } from './dang-ky-lam-lai.component';

/** Sinh viên: "Kết quả xét giao ĐATN" của từng hồ sơ (đợt + CTĐT) và gửi khiếu nại (A20). */
@Component({
  selector: 'app-ket-qua-xet-giao-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    FormsModule,
    NzAlertModule,
    NzButtonModule,
    NzCardModule,
    NzEmptyModule,
    NzInputModule,
    NzModalModule,
    NzSpinModule,
    NzTagModule,
    NzTimelineModule,
    DangKyLamLaiComponent,
    SnapshotXetGiaoComponent,
    TrangThaiTagComponent,
  ],
  template: `
    <section class="page-head">
      <div>
        <h2>Kết quả xét giao ĐATN</h2>
        <p>
          Kết quả xét điều kiện nhận đồ án tốt nghiệp theo quy chế áp dụng cho khóa của bạn. Nếu
          thấy chưa đúng (ví dụ điểm đã được phúc khảo / cải thiện), bạn có thể gửi khiếu nại trước
          khi có quyết định giao.
        </p>
      </div>
    </section>

    <nz-spin [nzSpinning]="dangTai()">
      @for (h of hoSo(); track h.svTrongDotId) {
        <nz-card class="ho-so" [nzTitle]="tieuDe" [nzExtra]="hanhDong">
          <ng-template #tieuDe>
            {{ h.tenDot }}
            <span class="phu">({{ h.maDot }} · {{ h.maCTDT }} – {{ h.tenCTDT }})</span>
          </ng-template>
          <ng-template #hanhDong>
            <app-trang-thai-tag [trangThai]="h.trangThai" />
            @if (h.trangThai === 'PHAI_LAM_LAI' || h.trangThai === 'KHONG_DU_DK') {
              <button nz-button nzSize="small" (click)="moLamLai(h)">Đăng ký làm lại</button>
            }
            @if (h.coTheKhieuNai) {
              <button nz-button nzSize="small" (click)="moKhieuNai(h)">Khiếu nại kết quả</button>
            }
          </ng-template>

          @if (h.daCoQuyetDinhGiao) {
            <nz-alert
              class="mb"
              nzType="success"
              nzShowIcon
              nzMessage="Đã có quyết định giao ĐATN."
            />
          }
          <app-snapshot-xet-giao [snapshots]="h.ketQuaMoiNhat ? [h.ketQuaMoiNhat] : []" />

          @if (h.khieuNai.length > 0) {
            <h4>Khiếu nại đã gửi</h4>
            <ul class="khieu-nai">
              @for (k of h.khieuNai; track k.id) {
                <li>
                  <nz-tag [nzColor]="trangThaiDon(k.trangThai).color">{{
                    trangThaiDon(k.trangThai).label
                  }}</nz-tag>
                  {{ k.ngayGui | date: 'dd/MM/yyyy HH:mm' }} – {{ k.noiDung }}
                  @if (k.ketQuaXuLy) {
                    <div class="phan-hoi"><strong>Phòng Đào tạo:</strong> {{ k.ketQuaXuLy }}</div>
                  }
                </li>
              }
            </ul>
          }

          <div class="dong-thoi-gian">
            <button nz-button nzSize="small" (click)="chuyenDongThoiGian(h)">
              {{
                dangMoDongThoiGian()[h.svTrongDotId] ? 'Ẩn dòng thời gian' : 'Xem dòng thời gian'
              }}
            </button>
            @if (dangMoDongThoiGian()[h.svTrongDotId] && dongThoiGian()[h.svTrongDotId]; as tl) {
              <h4>Dòng thời gian hồ sơ</h4>
              <nz-timeline>
                @for (s of tl.suKien; track $index) {
                  <nz-timeline-item>
                    <div class="su-kien">
                      @if (s.loai === 'TrangThai') {
                        <app-trang-thai-tag [trangThai]="s.ma" />
                      } @else {
                        <strong>{{ nhanSuKien(s) }}</strong>
                        @if (s.trangThai) {
                          <nz-tag [nzColor]="trangThaiDon(s.trangThai).color">{{
                            trangThaiDon(s.trangThai).label
                          }}</nz-tag>
                        }
                      }
                      <span class="phu">{{ s.thoiDiem | date: 'dd/MM/yyyy HH:mm' }}</span>
                      @if (s.chiTiet) {
                        <div class="phan-hoi">{{ s.chiTiet }}</div>
                      }
                    </div>
                  </nz-timeline-item>
                } @empty {
                  <nz-timeline-item>Chưa có sự kiện nào.</nz-timeline-item>
                }
              </nz-timeline>
            }
          </div>
        </nz-card>
      } @empty {
        @if (!dangTai()) {
          <nz-empty nzNotFoundContent="Bạn chưa có hồ sơ trong đợt ĐATN nào." />
        }
      }
    </nz-spin>

    <nz-modal
      [nzVisible]="dangKhieuNai() !== null"
      nzTitle="Khiếu nại kết quả xét giao"
      nzOkText="Gửi khiếu nại"
      [nzOkDisabled]="!noiDung().trim()"
      [nzOkLoading]="dangGui()"
      (nzOnCancel)="dangKhieuNai.set(null)"
      (nzOnOk)="guiKhieuNai()"
    >
      <ng-container *nzModalContent>
        <p>
          Trình bày lý do (vd. học phần nào đã có điểm mới, phúc khảo…). Phòng Đào tạo sẽ xử lý và
          phản hồi.
        </p>
        <textarea
          nz-input
          rows="5"
          maxlength="4000"
          aria-label="Nội dung khiếu nại"
          [ngModel]="noiDung()"
          (ngModelChange)="noiDung.set($event)"
        ></textarea>
      </ng-container>
    </nz-modal>

    <app-dang-ky-lam-lai [hoSo]="lamLai()" (dong)="lamLai.set(null)" (daDangKy)="daLamLai()" />
  `,
  styles: `
    .ho-so {
      margin-bottom: 16px;
    }
    .phu {
      color: rgba(0, 0, 0, 0.55);
      font-weight: normal;
    }
    .mb {
      margin-bottom: 12px;
    }
    h4 {
      margin: 16px 0 8px;
    }
    .khieu-nai {
      padding-left: 18px;
    }
    .khieu-nai li {
      margin-bottom: 8px;
    }
    .phan-hoi {
      margin-top: 4px;
    }
    .dong-thoi-gian {
      margin-top: 12px;
    }
    .su-kien {
      display: grid;
      gap: 2px;
    }
  `,
})
export class KetQuaXetGiaoPage {
  private readonly api = inject(HoSoCuaToiService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly trangThaiDon = nhanTrangThaiDon;
  protected readonly hoSo = signal<HoSoCuaToiXetGiaoItem[]>([]);
  protected readonly dangTai = signal(false);
  protected readonly dangKhieuNai = signal<HoSoCuaToiXetGiaoItem | null>(null);
  protected readonly lamLai = signal<HoSoCuaToiXetGiaoItem | null>(null);
  protected readonly noiDung = signal('');
  protected readonly dangGui = signal(false);
  /** Dòng thời gian đã tải theo svTrongDotId (tải một lần, bật/tắt để xem). */
  protected readonly dongThoiGian = signal<Record<number, HoSoCuaToiDongThoiGianItem>>({});
  protected readonly dangMoDongThoiGian = signal<Record<number, boolean>>({});

  constructor() {
    this.tai();
  }

  protected moLamLai(h: HoSoCuaToiXetGiaoItem): void {
    this.lamLai.set(h);
  }

  protected daLamLai(): void {
    this.lamLai.set(null);
    this.tai();
  }

  protected moKhieuNai(h: HoSoCuaToiXetGiaoItem): void {
    this.noiDung.set('');
    this.dangKhieuNai.set(h);
  }

  protected guiKhieuNai(): void {
    const h = this.dangKhieuNai();
    if (!h) {
      return;
    }
    this.dangGui.set(true);
    this.api
      .hoSoCuaToiKhieuNaiXetGiao({
        svTrongDotId: h.svTrongDotId,
        body: { noiDung: this.noiDung().trim() },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangGui.set(false);
          this.dangKhieuNai.set(null);
          this.message.success('Đã gửi khiếu nại. Phòng Đào tạo sẽ xử lý và phản hồi.');
          this.tai();
        },
        error: () => this.dangGui.set(false),
      });
  }

  protected chuyenDongThoiGian(h: HoSoCuaToiXetGiaoItem): void {
    const id = h.svTrongDotId;
    const moNay = !this.dangMoDongThoiGian()[id];
    this.dangMoDongThoiGian.update((m) => ({ ...m, [id]: moNay }));
    if (!moNay || this.dongThoiGian()[id]) {
      return;
    }
    this.api
      .hoSoCuaToiDongThoiGian({ svTrongDotId: id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (tl) => this.dongThoiGian.update((m) => ({ ...m, [id]: tl })),
        error: (e: unknown) => {
          this.dangMoDongThoiGian.update((m) => ({ ...m, [id]: false }));
          this.message.error(thongBaoLoi(e));
        },
      });
  }

  /** Nhãn tiếng Việt cho sự kiện không phải trạng thái (trạng thái hiển thị bằng app-trang-thai-tag). */
  protected nhanSuKien(s: HoSoDongThoiGianSuKien): string {
    switch (s.loai) {
      case 'DonTu':
        return `Đơn ${tenLoaiDon(s.ma as LoaiDon)}`;
      case 'Quyen':
        return `Nộp ${nhanLoaiBan(s.ma)}`;
      default:
        return s.loai;
    }
  }

  private tai(): void {
    this.dangTai.set(true);
    this.api
      .hoSoCuaToiXetGiao()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (rows) => {
          this.hoSo.set(rows);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }
}
