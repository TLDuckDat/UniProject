import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzEmptyModule } from 'ng-zorro-antd/empty';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { BaoCaoTienDoItem } from '../../api/models/bao-cao-tien-do-item';
import type { DonTienDoItem } from '../../api/models/don-tien-do-item';
import type { HoSoTienDoItem } from '../../api/models/ho-so-tien-do-item';
import { TienDoService } from '../../api/services/tien-do.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import {
  ngayVn,
  nhanLoaiDonTienDo,
  nhanTrangThaiDon,
  nhanTrangThaiMoc,
  tenMoc,
} from './tien-do-nhan';
import { TienDoTaiService } from './tien-do-tai.service';

/** Tab GVHD: khay «Đơn gia hạn chờ duyệt» đưa lên đầu trang, nút Lập phiếu giao & Nhận xét rõ nét. */
@Component({
  selector: 'app-tab-gv-tien-do',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    NzButtonModule,
    NzDrawerModule,
    NzEmptyModule,
    NzInputModule,
    NzInputNumberModule,
    NzModalModule,
    NzTableModule,
    NzTagModule,
  ],
  template: `
    @if (donGiaHan().length > 0) {
      <section class="upm-action-banner" aria-label="Đơn gia hạn chờ duyệt">
        <div class="upm-action-banner-head">
          <div class="upm-action-banner-title">
            <span>Đơn xin gia hạn mốc tiến độ chờ GVHD duyệt</span>
            <nz-tag nzColor="orange">{{ donGiaHan().length }} đơn chờ</nz-tag>
          </div>
        </div>
        <div class="ds-don">
          @for (d of donGiaHan(); track d.donTuId) {
            <div class="don">
              <div>
                <strong>{{ d.maSV }} – {{ d.hoTen }}</strong>
                <div class="phu">{{ d.noiDung }}</div>
              </div>
              <button nz-button nzType="primary" nzSize="small" (click)="moDuyetDon(d)">
                Duyệt gia hạn
              </button>
            </div>
          }
        </div>
      </section>
    }

    <nz-table
      #bang
      nzSize="middle"
      [nzData]="ds()"
      [nzLoading]="dangTai()"
      [nzPageSize]="20"
      [nzHideOnSinglePage]="true"
    >
      <thead>
        <tr>
          <th>Sinh viên</th>
          <th>Phiếu giao NV</th>
          <th>Mốc 1 · tuần 3–4</th>
          <th>Mốc 2 · tuần 8–9</th>
          <th>Mốc 3 · tuần 12–13</th>
          <th>Cảnh báo</th>
          <th>Thao tác</th>
        </tr>
      </thead>
      <tbody>
        @for (h of bang.data; track h.svTrongDotId) {
          <tr>
            <td>
              <strong>{{ h.maSV }}</strong> – {{ h.hoTen }}
            </td>
            <td>
              @if (h.coPhieu) {
                <nz-tag nzColor="green">Đã lập</nz-tag>
              } @else {
                <nz-tag nzColor="orange">Chưa lập phiếu</nz-tag>
              }
            </td>
            @for (m of h.cacMoc; track m.mocTienDoId) {
              <td>
                <nz-tag [nzColor]="nhan(m.trangThai).color">{{ nhan(m.trangThai).label }}</nz-tag>
                @if (m.baoCaoMoiNhat) {
                  <div class="phu">Nộp {{ ngay(m.baoCaoMoiNhat.ngayNop) }}</div>
                }
              </td>
            }
            <td>
              @if (h.canNhacRut) {
                <nz-tag nzColor="red">Bỏ 2 mốc – gợi ý xem xét RUT</nz-tag>
              }
              @if (h.coDonDangCho) {
                <nz-tag nzColor="orange">Có đơn chờ duyệt</nz-tag>
              }
            </td>
            <td class="hanh-dong">
              <button
                nz-button
                nzSize="small"
                [nzType]="h.coPhieu ? 'default' : 'primary'"
                (click)="moPhieuGiao(h)"
              >
                {{ h.coPhieu ? 'Sửa phiếu giao' : 'Lập phiếu giao' }}
              </button>
              @if (h.coPhieu) {
                <button nz-button nzSize="small" (click)="taiPhieuPdf(h)">Tải PDF</button>
              }
              <button nz-button nzSize="small" nzType="primary" nzGhost (click)="moChiTiet(h)">
                Nhận xét mốc
              </button>
            </td>
          </tr>
        } @empty {
          <tr>
            <td colspan="7">
              <nz-empty nzNotFoundContent="Bạn chưa hướng dẫn sinh viên nào trong đợt này." />
            </td>
          </tr>
        }
      </tbody>
    </nz-table>

    <nz-drawer
      [nzVisible]="chiTiet() !== null"
      [nzWidth]="560"
      [nzTitle]="'Nhận xét tiến độ – ' + (chiTiet()?.maSV ?? '') + ' · ' + (chiTiet()?.hoTen ?? '')"
      (nzOnClose)="chiTiet.set(null)"
    >
      <ng-container *nzDrawerContent>
        @for (m of chiTiet()?.cacMoc ?? []; track m.mocTienDoId) {
          <div class="moc">
            <div class="moc-dau">
              <div>
                <strong>{{ moc(m.maMoc) }}</strong>
                <nz-tag class="ml-6" [nzColor]="nhan(m.trangThai).color">{{
                  nhan(m.trangThai).label
                }}</nz-tag>
              </div>
              @if (m.baoCaoMoiNhat; as b) {
                <button nz-button nzType="primary" nzSize="small" (click)="moNhanXet(b)">
                  Nhận xét / chấm điểm
                </button>
              }
            </div>
            @if (m.baoCaoMoiNhat; as b) {
              <div class="phu mt-6">
                Nộp {{ ngay(b.ngayNop) }} · Hoàn thành {{ b.tyLeHoanThanhPct }}%
                @if (b.tenFile) {
                  · {{ b.tenFile }}
                }
                @if (b.diemTienDo !== null && b.diemTienDo !== undefined) {
                  · Điểm: <strong>{{ b.diemTienDo }}</strong>
                }
              </div>
              @if (b.gvhdNhanXet) {
                <div class="phu mt-6"><strong>Nhận xét đã ghi:</strong> {{ b.gvhdNhanXet }}</div>
              }
            } @else {
              <div class="phu mt-6">Sinh viên chưa nộp báo cáo ở mốc này.</div>
            }
          </div>
        }
      </ng-container>
    </nz-drawer>

    <nz-drawer
      [nzVisible]="phieuDang() !== null"
      [nzWidth]="520"
      [nzTitle]="
        'Phiếu giao nhiệm vụ ĐATN – ' +
        (phieuDang()?.maSV ?? '') +
        ' (' +
        (phieuDang()?.hoTen ?? '') +
        ')'
      "
      (nzOnClose)="phieuDang.set(null)"
    >
      <ng-container *nzDrawerContent>
        <div class="dong-form">
          <span>Ngày giao nhiệm vụ</span>
          <input
            nz-input
            type="date"
            [ngModel]="phieuNgayGiao()"
            (ngModelChange)="phieuNgayGiao.set($event)"
            aria-label="Ngày giao nhiệm vụ"
          />
        </div>
        <div class="dong-form">
          <span>Nội dung nhiệm vụ (bắt buộc)</span>
          <textarea
            nz-input
            rows="5"
            maxlength="4000"
            [ngModel]="phieuNoiDung()"
            (ngModelChange)="phieuNoiDung.set($event)"
            placeholder="Mô tả chi tiết nội dung nhiệm vụ đồ án tốt nghiệp..."
            aria-label="Nội dung nhiệm vụ"
          ></textarea>
        </div>
        <div class="dong-form">
          <span>Yêu cầu sản phẩm / kết quả đạt được</span>
          <textarea
            nz-input
            rows="4"
            maxlength="4000"
            [ngModel]="phieuYeuCau()"
            (ngModelChange)="phieuYeuCau.set($event)"
            placeholder="Thuyết minh, bản vẽ, phần mềm, mô hình..."
            aria-label="Yêu cầu sản phẩm"
          ></textarea>
        </div>
        <div class="thanh-nut">
          <button
            nz-button
            nzType="primary"
            [disabled]="!phieuNgayGiao() || !phieuNoiDung().trim()"
            [nzLoading]="dangLuu()"
            (click)="luuPhieuGiao()"
          >
            Lưu phiếu giao nhiệm vụ
          </button>
          @if (phieuDang()?.coPhieu) {
            <button nz-button (click)="taiPhieuPdf(phieuDang()!)">Tải PDF phiếu giao</button>
          }
        </div>
      </ng-container>
    </nz-drawer>

    <nz-modal
      [nzVisible]="nhanXetDang() !== null"
      nzTitle="Nhận xét báo cáo tiến độ"
      nzOkText="Lưu nhận xét"
      [nzOkLoading]="dangLuu()"
      (nzOnCancel)="nhanXetDang.set(null)"
      (nzOnOk)="luuNhanXet()"
    >
      <ng-container *nzModalContent>
        <span>Điểm tiến độ (0–10)</span>
        <nz-input-number
          [ngModel]="diem()"
          (ngModelChange)="diem.set($event)"
          [nzMin]="0"
          [nzMax]="10"
          [nzStep]="0.5"
          aria-label="Điểm tiến độ"
        />
        <span class="mt">Nhận xét</span>
        <textarea
          nz-input
          rows="4"
          maxlength="1000"
          [ngModel]="nhanXetText()"
          (ngModelChange)="nhanXetText.set($event)"
          aria-label="Nhận xét"
        ></textarea>
      </ng-container>
    </nz-modal>

    <nz-modal
      [nzVisible]="duyetDang() !== null"
      nzTitle="Duyệt đơn gia hạn"
      nzOkText="Đồng ý gia hạn"
      [nzOkLoading]="dangLuu()"
      (nzOnCancel)="duyetDang.set(null)"
      (nzOnOk)="duyetGiaHan(true)"
    >
      <ng-container *nzModalContent>
        <p>{{ duyetDang()?.noiDung }}</p>
        <span>Hạn mới – phải sau hạn hiện tại</span>
        <input
          nz-input
          type="date"
          [ngModel]="hanMoi()"
          (ngModelChange)="hanMoi.set($event)"
          aria-label="Hạn mới"
        />
        <div class="mt">
          <button nz-button nzDanger (click)="duyetGiaHan(false)">Từ chối đơn gia hạn</button>
        </div>
      </ng-container>
    </nz-modal>
  `,
  styles: `
    .ds-don {
      display: grid;
      gap: 8px;
    }
    .don {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 12px;
      background: #fff;
      border: 1px solid #fde68a;
      border-radius: 8px;
      padding: 10px 14px;
    }
    .phu {
      color: var(--upm-muted);
      font-size: 12.5px;
    }
    .moc {
      border: 1px solid var(--upm-border);
      border-radius: 8px;
      padding: 12px;
      margin-bottom: 10px;
    }
    .moc-dau {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 8px;
    }
    .ml-6 {
      margin-left: 6px;
    }
    .mt-6 {
      margin-top: 6px;
    }
    .mt {
      margin-top: 12px;
      display: block;
    }
    .hanh-dong {
      white-space: nowrap;
    }
    .hanh-dong button + button {
      margin-left: 6px;
    }
    .dong-form {
      display: grid;
      gap: 6px;
      margin-bottom: 14px;
    }
    .thanh-nut {
      display: flex;
      gap: 8px;
    }
  `,
})
export class TabGvTienDoComponent {
  readonly dotId = input.required<number>();

  private readonly api = inject(TienDoService);
  private readonly viecCho = inject(ViecChoXuLyService);
  private readonly taiFile = inject(TienDoTaiService, { optional: true });
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly nhan = nhanTrangThaiMoc;
  protected readonly moc = tenMoc;
  protected readonly ngay = ngayVn;
  protected readonly nhanDon = nhanLoaiDonTienDo;
  protected readonly nhanDonTrangThai = nhanTrangThaiDon;

  protected readonly ds = signal<HoSoTienDoItem[]>([]);
  protected readonly donGiaHan = signal<DonTienDoItem[]>([]);
  protected readonly dangTai = signal(false);
  protected readonly chiTiet = signal<HoSoTienDoItem | null>(null);
  protected readonly nhanXetDang = signal<BaoCaoTienDoItem | null>(null);
  protected readonly diem = signal<number | null>(null);
  protected readonly nhanXetText = signal('');
  protected readonly duyetDang = signal<DonTienDoItem | null>(null);
  protected readonly hanMoi = signal('');
  protected readonly dangLuu = signal(false);

  protected readonly phieuDang = signal<HoSoTienDoItem | null>(null);
  protected readonly phieuNgayGiao = signal('');
  protected readonly phieuNoiDung = signal('');
  protected readonly phieuYeuCau = signal('');

  constructor() {
    effect(() => {
      this.dotId();
      untracked(() => {
        this.tai();
      });
    });
  }

  protected moChiTiet(h: HoSoTienDoItem): void {
    this.chiTiet.set(h);
  }

  protected moPhieuGiao(h: HoSoTienDoItem): void {
    this.phieuDang.set(h);
    this.phieuNgayGiao.set(new Date().toISOString().slice(0, 10));
    this.phieuNoiDung.set('');
    this.phieuYeuCau.set('');
    if (h.coPhieu) {
      this.api
        .phieuGiaoLay({ id: h.svTrongDotId })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: (p) => {
            if (p) {
              this.phieuNgayGiao.set(p.ngayGiao);
              this.phieuNoiDung.set(p.noiDungNhiemVu);
              this.phieuYeuCau.set(p.yeuCauSanPham ?? '');
            }
          },
        });
    }
  }

  protected luuPhieuGiao(): void {
    const h = this.phieuDang();
    if (!h || !this.phieuNgayGiao() || !this.phieuNoiDung().trim()) return;
    this.dangLuu.set(true);
    this.api
      .phieuGiaoLuu({
        id: h.svTrongDotId,
        body: {
          ngayGiao: this.phieuNgayGiao(),
          noiDungNhiemVu: this.phieuNoiDung().trim(),
          yeuCauSanPham: this.phieuYeuCau().trim() || null,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.phieuDang.set(null);
          this.message.success('Đã lưu phiếu giao nhiệm vụ.');
          this.tai();
          this.viecCho.lamMoi();
        },
        error: () => this.dangLuu.set(false),
      });
  }

  protected taiPhieuPdf(h: HoSoTienDoItem): void {
    if (!this.taiFile) return;
    this.taiFile
      .taiPhieuPdf(h.svTrongDotId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = `phieu-giao-nhiem-vu-${h.maSV}.pdf`;
        a.click();
        URL.revokeObjectURL(url);
      });
  }

  protected moNhanXet(b: BaoCaoTienDoItem): void {
    this.nhanXetDang.set(b);
    this.diem.set(b.diemTienDo ?? null);
    this.nhanXetText.set(b.gvhdNhanXet ?? '');
  }

  protected luuNhanXet(): void {
    const b = this.nhanXetDang();
    if (!b) return;
    this.dangLuu.set(true);
    this.api
      .baoCaoNhanXet({
        id: b.id,
        body: { diemTienDo: this.diem(), nhanXet: this.nhanXetText().trim() || null },
      })
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.nhanXetDang.set(null);
          this.message.success('Đã lưu nhận xét.');
          this.tai();
        },
        error: () => this.dangLuu.set(false),
      });
  }

  protected moDuyetDon(d: DonTienDoItem): void {
    this.hanMoi.set('');
    this.duyetDang.set(d);
  }

  protected duyetGiaHan(dongY: boolean): void {
    const d = this.duyetDang();
    if (!d) return;
    if (dongY && !this.hanMoi()) {
      this.message.warning('Cần nhập hạn mới.');
      return;
    }
    this.dangLuu.set(true);
    this.api
      .tienDoDuyetDon({
        id: d.donTuId,
        body: {
          dongY,
          hanMoi: dongY ? this.hanMoi() : null,
          lyDo: dongY ? null : 'Không đồng ý gia hạn.',
        },
      })
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.duyetDang.set(null);
          this.message.success('Đã xử lý đơn.');
          this.tai();
          this.viecCho.lamMoi();
        },
        error: () => this.dangLuu.set(false),
      });
  }

  private tai(): void {
    this.dangTai.set(true);
    this.api
      .tienDoGvDanhSach({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.ds.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
    this.api
      .tienDoDonDanhSach({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) =>
        this.donGiaHan.set(ds.filter((d) => d.loaiDon === 'GiaHan' && d.trangThai === 'ChoXuLy')),
      );
  }
}
