import { DatePipe, DecimalPipe } from '@angular/common';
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
import { FormsModule } from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCheckboxModule } from 'ng-zorro-antd/checkbox';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzInputNumberModule } from 'ng-zorro-antd/input-number';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTagModule } from 'ng-zorro-antd/tag';

import type { HoSoTienDoItem } from '../../api/models/ho-so-tien-do-item';
import type { ThongBaoItem } from '../../api/models/thong-bao-item';
import { TienDoService } from '../../api/services/tien-do.service';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { ngayVn, nhanLoaiDonTienDo, nhanTrangThaiMoc, tenMoc } from './tien-do-nhan';
import { TienDoTaiService } from './tien-do-tai.service';

/** Tab SV: timeline 3 mốc kèm nút «Nộp báo cáo mốc này» trực tiếp trên từng mốc, phiếu giao nhiệm vụ, xin gia hạn / dừng. */
@Component({
  selector: 'app-tab-sv-tien-do',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    NzAlertModule,
    NzButtonModule,
    NzCheckboxModule,
    NzDrawerModule,
    NzInputModule,
    NzInputNumberModule,
    NzModalModule,
    NzSelectModule,
    NzTagModule,
  ],
  template: `
    <nav class="upm-subtabs" role="tablist" aria-label="Các mục tiến độ của sinh viên">
      <button
        type="button"
        role="tab"
        class="upm-subtab"
        [class.is-active]="tabCon() === 'moc'"
        [attr.aria-selected]="tabCon() === 'moc'"
        (click)="tabCon.set('moc')"
      >
        <span>1. Báo cáo 3 mốc &amp; Phiếu giao NV</span>
        @if (hoSo(); as h) {
          <span class="upm-tab-badge upm-tab-badge--calm">{{ h.cacMoc.length }} mốc</span>
        }
      </button>

      <button
        type="button"
        role="tab"
        class="upm-subtab"
        [class.is-active]="tabCon() === 'thong-bao'"
        [attr.aria-selected]="tabCon() === 'thong-bao'"
        (click)="tabCon.set('thong-bao')"
      >
        <span>2. Thông báo nhắc mốc</span>
        <span class="upm-tab-badge" [class.upm-tab-badge--calm]="soChuaDoc() === 0">
          {{ soChuaDoc() > 0 ? soChuaDoc() + ' mới' : thongBao().length }}
        </span>
      </button>
    </nav>

    <div role="tabpanel" [hidden]="tabCon() !== 'moc'">
      @if (hoSo(); as h) {
        @if (h.coDonDangCho) {
          <nz-alert
            class="mb"
            nzType="info"
            nzShowIcon
            nzMessage="Bạn đang có đơn tiến độ chờ duyệt."
          />
        }
        <div class="thanh">
          <div class="thanh-trai">
            @if (h.coPhieu) {
              <button nz-button nzType="primary" nzGhost (click)="taiPhieu()">
                Tải phiếu giao nhiệm vụ (PDF)
              </button>
            } @else {
              <nz-tag nzColor="default">Chờ GVHD lập phiếu giao nhiệm vụ</nz-tag>
            }
            <button nz-button nzType="primary" (click)="moNop()">Nộp báo cáo tiến độ</button>
          </div>
          <div class="thanh-phai">
            <button nz-button (click)="moDon('GiaHan')">Xin gia hạn mốc</button>
            <button nz-button nzDanger (click)="moDon('XinDung')">Xin dừng ĐATN</button>
          </div>
        </div>

        <div class="timeline">
          @for (m of h.cacMoc; track m.mocTienDoId) {
            <div
              class="moc"
              [class.qua-han]="m.trangThai === 'KhongNop'"
              [class.da-nop]="!!m.baoCaoMoiNhat"
            >
              <div class="moc-dau">
                <div>
                  <div class="tieu-de">{{ moc(m.maMoc) }}</div>
                  <div class="han">
                    Hạn nộp: <strong>{{ ngay(m.hanHieuLuc) }}</strong>
                    @if (m.daGiaHan) {
                      <nz-tag nzColor="blue">Đã gia hạn</nz-tag>
                    }
                    @if (m.yeuCauToiThieuPct) {
                      <span class="phu">· yêu cầu tối thiểu {{ m.yeuCauToiThieuPct }}%</span>
                    }
                  </div>
                </div>
                <div class="moc-dau-phai">
                  <nz-tag [nzColor]="nhan(m.trangThai).color">{{ nhan(m.trangThai).label }}</nz-tag>
                  <button
                    nz-button
                    nzSize="small"
                    [nzType]="m.baoCaoMoiNhat ? 'default' : 'primary'"
                    (click)="moNop(m.mocTienDoId, m.yeuCauToiThieuPct)"
                  >
                    {{ m.baoCaoMoiNhat ? 'Nộp lại mốc này' : 'Nộp báo cáo mốc này' }}
                  </button>
                </div>
              </div>

              @if (m.baoCaoMoiNhat; as b) {
                <div class="ket-qua-nop">
                  <div class="phu">
                    Đã nộp {{ b.ngayNop | date: 'dd/MM/yyyy HH:mm' }} · Hoàn thành
                    <strong>{{ b.tyLeHoanThanhPct | number: '1.0-0' }}%</strong>
                    @if (b.tenFile) {
                      · <code>{{ b.tenFile }}</code>
                    }
                    @if (b.diemTienDo !== null && b.diemTienDo !== undefined) {
                      ·
                      <nz-tag nzColor="green"
                        >Điểm tiến độ: {{ b.diemTienDo | number: '1.1-1' }}</nz-tag
                      >
                    }
                  </div>
                  @if (b.gvhdNhanXet) {
                    <div class="nhan-xet"><strong>GVHD nhận xét:</strong> {{ b.gvhdNhanXet }}</div>
                  }
                </div>
              }
            </div>
          }
        </div>
      } @else {
        <nz-alert
          nzType="info"
          nzShowIcon
          nzMessage="Bạn chưa có hồ sơ ĐATN trong đợt đang chọn."
          nzDescription="Nếu bạn thuộc đợt khác, hãy chuyển «Đợt làm việc» ở góc trên màn hình."
        />
      }
    </div>

    <div role="tabpanel" [hidden]="tabCon() !== 'thong-bao'">
      @for (t of thongBao(); track t.id) {
        <div
          class="tb"
          role="button"
          tabindex="0"
          [class.chua-doc]="!t.daDoc"
          (click)="danhDau(t)"
          (keydown.enter)="danhDau(t)"
        >
          <strong>{{ t.tieuDe }}</strong>
          <div class="phu">{{ t.noiDung }}</div>
        </div>
      } @empty {
        <p class="phu">Hiện chưa có thông báo nhắc mốc nào.</p>
      }
    </div>

    <nz-drawer
      [nzVisible]="formNop()"
      [nzWidth]="480"
      nzTitle="Nộp báo cáo tiến độ"
      (nzOnClose)="formNop.set(false)"
    >
      <ng-container *nzDrawerContent>
        <p class="phu">File PDF hoặc DOCX, tối đa 20 MB. Chỉ nộp khi hồ sơ đang thực hiện.</p>
        <div class="dong">
          <span>Mốc báo cáo</span>
          <nz-select
            class="full"
            [ngModel]="mocChon()"
            (ngModelChange)="mocChon.set($event)"
            aria-label="Chọn mốc"
          >
            @for (m of hoSo()?.cacMoc ?? []; track m.mocTienDoId) {
              <nz-option [nzValue]="m.mocTienDoId" [nzLabel]="moc(m.maMoc)" />
            }
          </nz-select>
        </div>
        <div class="dong">
          <span>Tỉ lệ hoàn thành (%)</span>
          <nz-input-number
            [ngModel]="tyLe()"
            (ngModelChange)="tyLe.set($event ?? 0)"
            [nzMin]="0"
            [nzMax]="100"
            aria-label="Tỉ lệ hoàn thành"
          />
        </div>
        <div class="dong">
          <span>File báo cáo (.pdf, .docx)</span>
          <input
            type="file"
            accept=".pdf,.docx"
            (change)="chonFile($event)"
            aria-label="File báo cáo"
          />
        </div>
        <!-- eslint-disable-next-line @angular-eslint/template/label-has-associated-control -- NG-ZORRO dựng <input> bên trong label -->
        <label nz-checkbox [ngModel]="camKet()" (ngModelChange)="camKet.set($event)">
          Tôi cam kết không dùng AI để viết hộ hoặc bịa số liệu trong báo cáo này.
        </label>
        <div class="dong mt-14">
          <button
            nz-button
            nzType="primary"
            [disabled]="!file() || !camKet() || !mocChon()"
            [nzLoading]="dangGui()"
            (click)="gui()"
          >
            Nộp báo cáo
          </button>
        </div>
      </ng-container>
    </nz-drawer>

    <nz-modal
      [nzVisible]="donLoai() !== null"
      [nzTitle]="'Gửi đơn: ' + nhanDon(donLoai() ?? '')"
      nzOkText="Gửi đơn"
      [nzOkDisabled]="!donNoiDung().trim()"
      [nzOkLoading]="dangGui()"
      (nzOnCancel)="donLoai.set(null)"
      (nzOnOk)="guiDon()"
    >
      <ng-container *nzModalContent>
        <textarea
          nz-input
          rows="4"
          maxlength="4000"
          placeholder="Trình bày rõ lý do đề nghị..."
          [ngModel]="donNoiDung()"
          (ngModelChange)="donNoiDung.set($event)"
          aria-label="Nội dung đơn"
        ></textarea>
        <p class="phu">
          Gia hạn do GVHD duyệt (hạn mới phải sau hạn cũ). Xin dừng do Trưởng Bộ môn duyệt.
        </p>
      </ng-container>
    </nz-modal>
  `,
  styles: `
    .thanh {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 8px;
      margin-bottom: 14px;
    }
    .thanh-trai,
    .thanh-phai {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
    }
    .timeline {
      display: grid;
      gap: 12px;
    }
    .moc {
      border: 1px solid var(--upm-border);
      background: #ffffff;
      border-radius: 10px;
      padding: 14px 16px;
    }
    .moc.da-nop {
      border-color: #bbf7d0;
    }
    .moc.qua-han {
      border-color: #fca5a5;
      background: #fef2f2;
    }
    .moc-dau {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: flex-start;
      gap: 10px;
    }
    .moc-dau-phai {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .tieu-de {
      font-weight: 700;
      font-size: 14.5px;
      margin-bottom: 4px;
    }
    .han {
      font-size: 13px;
    }
    .ket-qua-nop {
      margin-top: 10px;
      padding-top: 10px;
      border-top: 1px dashed #e2e8f0;
    }
    .phu {
      color: var(--upm-muted);
      font-size: 13px;
    }
    .nhan-xet {
      margin-top: 6px;
      background: #f8fafc;
      border: 1px solid #e2e8f0;
      padding: 8px 10px;
      border-radius: 6px;
      font-size: 13px;
    }
    .mb {
      display: block;
      margin-bottom: 12px;
    }
    h4 {
      margin: 24px 0 8px;
    }
    .tb {
      border: 1px solid var(--upm-border);
      background: #fff;
      border-radius: 8px;
      padding: 10px 12px;
      margin-bottom: 8px;
      cursor: pointer;
    }
    .tb.chua-doc {
      border-left: 4px solid var(--utc2-gold, #f5d033);
      background: var(--utc2-gold-cream, #fcf9e3);
    }
    .dong {
      margin-bottom: 14px;
      display: grid;
      gap: 4px;
    }
    .full {
      width: 100%;
    }
    .mt-14 {
      margin-top: 14px;
    }
  `,
})
export class TabSvTienDoComponent {
  readonly dotId = input.required<number>();

  private readonly api = inject(TienDoService);
  private readonly taiFile = inject(TienDoTaiService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly gioiHanTep = inject(GioiHanTepService);

  protected readonly moc = tenMoc;
  protected readonly nhan = nhanTrangThaiMoc;
  protected readonly nhanDon = nhanLoaiDonTienDo;
  protected readonly ngay = ngayVn;

  protected readonly hoSo = signal<HoSoTienDoItem | null>(null);
  protected readonly thongBao = signal<ThongBaoItem[]>([]);
  protected readonly tabCon = signal<'moc' | 'thong-bao'>('moc');
  protected readonly soChuaDoc = computed(() => this.thongBao().filter((t) => !t.daDoc).length);
  protected readonly formNop = signal(false);
  protected readonly mocChon = signal<number | null>(null);
  protected readonly tyLe = signal(0);
  protected readonly camKet = signal(false);
  protected readonly file = signal<File | null>(null);
  protected readonly dangGui = signal(false);
  protected readonly donLoai = signal<string | null>(null);
  protected readonly donNoiDung = signal('');

  constructor() {
    effect(() => {
      this.dotId();
      untracked(() => {
        this.tai();
      });
    });
    this.taiThongBao();
  }

  protected moNop(mocTienDoId?: number, goiYTyLe?: number | null): void {
    const chon =
      mocTienDoId ??
      this.hoSo()?.cacMoc.find(
        (m) => m.trangThai === null || m.trangThai === 'CanhBao' || m.trangThai === 'KhongNop',
      )?.mocTienDoId ??
      this.hoSo()?.cacMoc[0]?.mocTienDoId ??
      null;
    this.mocChon.set(chon);
    this.tyLe.set(goiYTyLe ?? 0);
    this.camKet.set(false);
    this.file.set(null);
    this.formNop.set(true);
  }

  protected chonFile(e: Event): void {
    const input = e.target as HTMLInputElement;
    const tep = input.files?.[0] ?? null;
    if (!tep) {
      this.file.set(null);
      return;
    }
    this.gioiHanTep
      .kiemFile(tep, 'TaiLieuKhac')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((loi) => {
        if (loi) {
          this.message.error(loi);
          input.value = '';
          this.file.set(null);
          return;
        }
        this.file.set(tep);
      });
  }

  protected gui(): void {
    const h = this.hoSo();
    const f = this.file();
    const mocId = this.mocChon();
    if (!h || !f || mocId == null || !this.camKet()) return;
    this.dangGui.set(true);
    this.api
      .baoCaoTienDoNop({
        id: h.svTrongDotId,
        body: { MocTienDoId: mocId, TyLeHoanThanhPct: this.tyLe(), CamKetAI: true, File: f },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangGui.set(false);
          this.formNop.set(false);
          this.message.success('Đã nộp báo cáo tiến độ.');
          this.tai();
        },
        error: () => this.dangGui.set(false),
      });
  }

  protected moDon(loai: string): void {
    this.donLoai.set(loai);
    this.donNoiDung.set('');
  }

  protected guiDon(): void {
    const h = this.hoSo();
    const loai = this.donLoai();
    if (!h || !loai) return;
    this.dangGui.set(true);
    this.api
      .donTienDoTao({
        id: h.svTrongDotId,
        body: { loaiDon: loai as never, noiDung: this.donNoiDung().trim() },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangGui.set(false);
          this.donLoai.set(null);
          this.message.success('Đã gửi đơn.');
          this.tai();
        },
        error: () => this.dangGui.set(false),
      });
  }

  protected taiPhieu(): void {
    const h = this.hoSo();
    if (!h) return;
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

  protected danhDau(t: ThongBaoItem): void {
    if (t.daDoc) return;
    this.api
      .thongBaoDaDoc({ id: t.id })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.taiThongBao());
  }

  private tai(): void {
    this.api
      .tienDoCuaToi({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.hoSo.set(ds[0] ?? null));
  }

  private taiThongBao(): void {
    this.api
      .thongBaoDanhSach()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.thongBao.set(ds));
  }
}
