import { ChangeDetectionStrategy, Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormControl,
  FormGroup,
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCardModule } from 'ng-zorro-antd/card';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzSelectModule } from 'ng-zorro-antd/select';

import {
  RuleSetCohort,
  RuleSetItem,
  RuleSetRequest,
  ThamSoBoMonRequest,
  ThamSoDaoVanRequest,
  QuanTriApiService,
} from './quan-tri-api.service';

interface RuleSetControls {
  maRuleSet: FormControl<string>;
  tenRuleSet: FormControl<string>;
  canCuPhapLy: FormControl<string>;
  maxTCChuaTichLuy: FormControl<number>;
  gpaBaoVeMin: FormControl<number>;
  gpaTotNghiepMin: FormControl<number>;
  diemDatDATN: FormControl<number>;
  trongSoQT: FormControl<number>;
  heSoThoiGianToiDa: FormControl<number>;
  minTVHoiDong: FormControl<number>;
  maxTVHoiDong: FormControl<number>;
  nguongHaHangHocLaiPct: FormControl<number>;
  haHangKhiKyLuat: FormControl<boolean>;
  hieuLucTu: FormControl<string>;
  hieuLucDen: FormControl<string>;
}
interface CohortControls {
  ranges: FormControl<string>;
}
interface DepartmentControls {
  boMonId: FormControl<number>;
  ruleSetId: FormControl<number>;
  tachDiemKhac: FormControl<boolean>;
  soNgaySuaGapToiDa: FormControl<number>;
  dungHanKhiNghiTamThoi: FormControl<boolean>;
}
interface PlagiarismControls {
  khoaId: FormControl<number>;
  ruleSetId: FormControl<number>;
  chuongTrinh: FormControl<string>;
  bat: FormControl<boolean>;
  nguongPhanTram: FormControl<number>;
}

@Component({
  selector: 'app-rule-set-page',
  standalone: true,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    NzButtonModule,
    NzCardModule,
    NzDrawerModule,
    NzFormModule,
    NzInputModule,
    NzSelectModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="page-head">
      <h1>RuleSet &amp; tham số quy chế</h1>
      <button nz-button nzType="primary" (click)="moForm()">Tạo phiên bản</button>
    </section>

    <nav class="upm-subtabs" role="tablist" aria-label="Các mục cấu hình quy chế">
      <button
        type="button"
        role="tab"
        class="upm-subtab"
        [class.is-active]="tabCon() === 'so-sanh'"
        [attr.aria-selected]="tabCon() === 'so-sanh'"
        (click)="tabCon.set('so-sanh')"
      >
        <span>1. Phiên bản &amp; So sánh RuleSet</span>
        <span class="upm-tab-badge upm-tab-badge--calm">{{ ruleSets().length }}</span>
      </button>

      <button
        type="button"
        role="tab"
        class="upm-subtab"
        [class.is-active]="tabCon() === 'tham-so'"
        [attr.aria-selected]="tabCon() === 'tham-so'"
        (click)="tabCon.set('tham-so')"
      >
        <span>2. Gán khóa học, Tham số Bộ môn &amp; Đạo văn</span>
      </button>
    </nav>

    <div role="tabpanel" [hidden]="tabCon() !== 'so-sanh'">
      <div class="compare-select">
        <label
          >Phiên bản A
          <nz-select [ngModel]="leftId()" (ngModelChange)="chonTrai($event)">
            @for (r of ruleSets(); track r.id) {
              <nz-option [nzValue]="r.id" [nzLabel]="nhanRuleSet(r)" />
            }</nz-select
        ></label>
        <label
          >Phiên bản B
          <nz-select [ngModel]="rightId()" (ngModelChange)="chonPhai($event)">
            @for (r of ruleSets(); track r.id) {
              <nz-option [nzValue]="r.id" [nzLabel]="nhanRuleSet(r)" />
            }</nz-select
        ></label>
      </div>
      <div class="compare-grid">
        @for (item of [left(), right()]; track $index) {
          @if (item) {
            <nz-card [nzTitle]="nhanRuleSet(item)">
              <p>{{ lamSachChuoi(item.canCuPhapLy) || 'Chưa khai căn cứ pháp lý' }}</p>
              <dl>
                <dt>Trọng số điểm</dt>
                <dd>Quá trình {{ item.trongSoQT }} · Hội đồng {{ 1 - item.trongSoQT }}</dd>
                <dt>TC chưa tích lũy tối đa</dt>
                <dd>{{ item.maxTCChuaTichLuy }}</dd>
                <dt>GPA bảo vệ / tốt nghiệp</dt>
                <dd>{{ item.gpaBaoVeMin }} / {{ item.gpaTotNghiepMin }}</dd>
                <dt>Điểm ĐATN tối thiểu</dt>
                <dd>{{ item.diemDatDATN }}</dd>
                <dt>Số thành viên hội đồng</dt>
                <dd>{{ item.minTVHoiDong }}–{{ item.maxTVHoiDong }}</dd>
                <dt>Hiệu lực</dt>
                <dd>{{ item.hieuLucTu }} – {{ item.hieuLucDen || 'không giới hạn' }}</dd>
                <dt>Khóa học được gán</dt>
                <dd>{{ cohortLabel(item.id) }}</dd>
              </dl>
              <div class="actions">
                <button nz-button (click)="moForm(item)" [disabled]="item.daSuDung">Sửa</button>
                <button nz-button nzType="primary" nzGhost (click)="nhanBan(item)">Nhân bản</button>
              </div>
            </nz-card>
          }
        }
      </div>
    </div>

    <div role="tabpanel" [hidden]="tabCon() !== 'tham-so'">
      <div class="config-grid">
        <nz-card nzTitle="Gán khóa học">
          <p>Mỗi dòng nhập một khoảng khóa học, ví dụ: <code>64-65</code>, <code>67-*</code>.</p>
          <form [formGroup]="cohortForm" (ngSubmit)="luuKhoaHoc()">
            <textarea
              nz-input
              rows="5"
              formControlName="ranges"
              aria-label="Các khoảng khóa học"
            ></textarea>
            <button
              nz-button
              nzType="primary"
              [disabled]="!leftId() || !!left()?.daSuDung || !!left()?.daVoHieu"
            >
              Lưu khoảng khóa học
            </button>
          </form>
        </nz-card>
        <nz-card nzTitle="Tham số bộ môn">
          <p>Thiết lập quy định riêng cho từng bộ môn theo phiên bản quy chế.</p>
          <form nz-form [formGroup]="departmentForm" (ngSubmit)="luuThamSoBoMon()">
            <nz-form-item
              ><nz-form-label>ID bộ môn</nz-form-label
              ><nz-form-control
                ><input nz-input type="number" formControlName="boMonId" /></nz-form-control
            ></nz-form-item>
            <nz-form-item
              ><nz-form-label>Quy chế</nz-form-label
              ><nz-form-control
                ><nz-select formControlName="ruleSetId">
                  @for (r of ruleSets(); track r.id) {
                    <nz-option [nzValue]="r.id" [nzLabel]="nhanRuleSet(r)" />
                  }</nz-select></nz-form-control
            ></nz-form-item>
            <nz-form-item
              ><nz-form-label>Số ngày sửa gấp tối đa</nz-form-label
              ><nz-form-control
                ><input
                  nz-input
                  type="number"
                  formControlName="soNgaySuaGapToiDa" /></nz-form-control
            ></nz-form-item>
            <label><input type="checkbox" formControlName="tachDiemKhac" /> Tách điểm khác</label
            ><br />
            <label
              ><input type="checkbox" formControlName="dungHanKhiNghiTamThoi" /> Dừng hạn khi nghỉ
              tạm thời</label
            ><br />
            <button nz-button type="button" (click)="taiThamSoBoMon()">Tải cài đặt hiện có</button>
            <button nz-button nzType="primary" [disabled]="!!left()?.daSuDung">
              Lưu tham số bộ môn
            </button>
          </form>
        </nz-card>
        <nz-card nzTitle="Tham số đạo văn theo Khoa và Chương trình">
          <form nz-form [formGroup]="plagiarismForm" (ngSubmit)="luuThamSoDaoVan()">
            <nz-form-item
              ><nz-form-label>ID khoa</nz-form-label
              ><nz-form-control
                ><input nz-input type="number" formControlName="khoaId" /></nz-form-control
            ></nz-form-item>
            <nz-form-item
              ><nz-form-label>ID quy chế</nz-form-label
              ><nz-form-control
                ><input nz-input type="number" formControlName="ruleSetId" /></nz-form-control
            ></nz-form-item>
            <nz-form-item
              ><nz-form-label>Chương trình</nz-form-label
              ><nz-form-control
                ><nz-select formControlName="chuongTrinh"
                  ><nz-option nzValue="DaiTra" nzLabel="Đại trà" /><nz-option
                    nzValue="CLC"
                    nzLabel="CLC" /><nz-option
                    nzValue="TienTien"
                    nzLabel="Tiên tiến" /></nz-select></nz-form-control
            ></nz-form-item>
            <nz-form-item
              ><nz-form-label>Ngưỡng tỷ lệ trùng (%)</nz-form-label
              ><nz-form-control
                ><input
                  nz-input
                  type="number"
                  step="0.1"
                  formControlName="nguongPhanTram" /></nz-form-control
            ></nz-form-item>
            <label><input type="checkbox" formControlName="bat" /> Bật kiểm tra đạo văn</label
            ><br />
            <button nz-button type="button" (click)="taiThamSoDaoVan()">Tải cài đặt hiện có</button>
            <button nz-button nzType="primary" [disabled]="!!left()?.daSuDung">
              Lưu tham số đạo văn
            </button>
          </form>
        </nz-card>
      </div>
    </div>
    <nz-drawer
      [nzVisible]="drawer()"
      [nzTitle]="editing() ? 'Sửa RuleSet' : 'Tạo RuleSet'"
      [nzWidth]="600"
      (nzOnClose)="drawer.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form nz-form [formGroup]="form" (ngSubmit)="luu()">
          <nz-form-item
            ><nz-form-label>Mã (tự tăng nếu để trống)</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                formControlName="maRuleSet"
                placeholder="Tự động tăng nếu để trống (VD: RS001)" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label nzRequired>Tên</nz-form-label
            ><nz-form-control><input nz-input formControlName="tenRuleSet" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Căn cứ pháp lý</nz-form-label
            ><nz-form-control><input nz-input formControlName="canCuPhapLy" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>TC chưa tích lũy tối đa</nz-form-label
            ><nz-form-control
              ><input nz-input type="number" formControlName="maxTCChuaTichLuy" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>GPA bảo vệ tối thiểu</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                type="number"
                step="0.01"
                formControlName="gpaBaoVeMin" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>GPA tốt nghiệp tối thiểu</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                type="number"
                step="0.01"
                formControlName="gpaTotNghiepMin" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Điểm ĐATN đạt</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                type="number"
                step="0.1"
                formControlName="diemDatDATN" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Trọng số QT (HĐ = 1 − QT)</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                type="number"
                step="0.01"
                formControlName="trongSoQT" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Hệ số thời gian tối đa</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                type="number"
                step="0.1"
                formControlName="heSoThoiGianToiDa" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Thành viên hội đồng tối thiểu</nz-form-label
            ><nz-form-control
              ><input nz-input type="number" formControlName="minTVHoiDong" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Thành viên hội đồng tối đa</nz-form-label
            ><nz-form-control
              ><input nz-input type="number" formControlName="maxTVHoiDong" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Ngưỡng hạ hạng học lại (%)</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                type="number"
                step="0.1"
                formControlName="nguongHaHangHocLaiPct" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Hiệu lực từ</nz-form-label
            ><nz-form-control
              ><input nz-input type="date" formControlName="hieuLucTu" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Hiệu lực đến</nz-form-label
            ><nz-form-control
              ><input nz-input type="date" formControlName="hieuLucDen" /></nz-form-control
          ></nz-form-item>
          <button nz-button nzType="primary" [disabled]="form.invalid">Lưu</button>
        </form>
      </ng-container>
    </nz-drawer>
  `,
  styles: `
    :host {
      display: block;
      padding: 20px;
    }
    .page-head,
    .compare-select,
    .actions {
      display: flex;
      gap: 12px;
      align-items: center;
    }
    .page-head h1 {
      margin-right: auto;
    }
    .compare-select {
      margin-bottom: 16px;
    }
    .compare-select label {
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .compare-select nz-select {
      min-width: 280px;
    }
    .compare-grid,
    .config-grid {
      display: grid;
      grid-template-columns: repeat(2, minmax(0, 1fr));
      gap: 16px;
      margin-bottom: 16px;
    }
    .config-grid nz-card:last-child {
      grid-column: span 2;
    }
    dl {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 6px 16px;
      margin: 16px 0;
    }
    dt {
      color: #666;
    }
    dd {
      margin: 0;
    }
    form {
      margin-top: 12px;
    }
    @media (max-width: 800px) {
      .compare-grid,
      .config-grid {
        grid-template-columns: 1fr;
      }
      .config-grid nz-card:last-child {
        grid-column: auto;
      }
      .compare-select {
        align-items: stretch;
        flex-direction: column;
      }
    }
  `,
})
export class RuleSetPage {
  private readonly api = inject(QuanTriApiService);
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly message = inject(NzMessageService);
  readonly ruleSets = signal<RuleSetItem[]>([]);
  readonly tabCon = signal<'so-sanh' | 'tham-so'>('so-sanh');
  readonly leftId = signal<number | null>(null);
  readonly rightId = signal<number | null>(null);
  readonly cohorts = signal<Record<number, RuleSetCohort[]>>({});
  readonly drawer = signal(false);
  readonly editing = signal<number | null>(null);
  readonly left = () => this.ruleSets().find((x) => x.id === this.leftId()) ?? null;
  readonly right = () => this.ruleSets().find((x) => x.id === this.rightId()) ?? null;
  readonly form: FormGroup<RuleSetControls> = this.fb.group({
    maRuleSet: this.fb.control(''),
    tenRuleSet: this.fb.control('', Validators.required),
    canCuPhapLy: this.fb.control(''),
    maxTCChuaTichLuy: this.fb.control(10),
    gpaBaoVeMin: this.fb.control(2),
    gpaTotNghiepMin: this.fb.control(2),
    diemDatDATN: this.fb.control(5.5),
    trongSoQT: this.fb.control(0.4),
    heSoThoiGianToiDa: this.fb.control(2),
    minTVHoiDong: this.fb.control(3),
    maxTVHoiDong: this.fb.control(5),
    nguongHaHangHocLaiPct: this.fb.control(0),
    haHangKhiKyLuat: this.fb.control(false),
    hieuLucTu: this.fb.control('2026-01-01'),
    hieuLucDen: this.fb.control(''),
  });
  readonly cohortForm: FormGroup<CohortControls> = this.fb.group({ ranges: this.fb.control('') });
  readonly departmentForm: FormGroup<DepartmentControls> = this.fb.group({
    boMonId: this.fb.control(0),
    ruleSetId: this.fb.control(0),
    tachDiemKhac: this.fb.control(false),
    soNgaySuaGapToiDa: this.fb.control(1),
    dungHanKhiNghiTamThoi: this.fb.control(false),
  });
  readonly plagiarismForm: FormGroup<PlagiarismControls> = this.fb.group({
    khoaId: this.fb.control(0),
    ruleSetId: this.fb.control(0),
    chuongTrinh: this.fb.control('DaiTra'),
    bat: this.fb.control(false),
    nguongPhanTram: this.fb.control(20),
  });
  constructor() {
    this.tai();
  }
  protected tai(): void {
    this.api
      .ruleSets()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((page) => {
        this.ruleSets.set(page.items);
        if (page.items.length) {
          this.chonTrai(page.items[0].id);
          this.chonPhai(page.items[1]?.id ?? page.items[0].id);
          page.items.forEach((x) => this.taiKhoaHoc(x.id));
        }
      });
  }
  protected chonTrai(id: number): void {
    this.leftId.set(id);
    this.taiKhoaHoc(id);
    this.departmentForm.controls.ruleSetId.setValue(id);
    this.plagiarismForm.controls.ruleSetId.setValue(id);
  }
  protected chonPhai(id: number): void {
    this.rightId.set(id);
    this.taiKhoaHoc(id);
  }
  protected cohortLabel(id: number): string {
    return (
      (this.cohorts()[id] ?? []).map((x) => `${x.khoaHocTu}–${x.khoaHocDen ?? '∞'}`).join(', ') ||
      'Chưa gán'
    );
  }
  protected lamSachChuoi(s: string | null | undefined): string {
    if (!s) return '';
    return s
      .replace(/UTC-/g, 'QC-')
      .replace(/\s+UTC\s+/g, ' ')
      .replace(/ĐHGTVT/g, 'Đào tạo')
      .replace(/\s*\([^)]*\)/g, '')
      .trim();
  }
  protected nhanRuleSet(r: RuleSetItem): string {
    const ma = this.lamSachChuoi(r.maRuleSet);
    const ten = this.lamSachChuoi(r.tenRuleSet);
    return ten ? `${ma} · ${ten}` : ma;
  }
  protected luuKhoaHoc(): void {
    const id = this.leftId();
    if (!id) return;
    const rows: RuleSetCohort[] = [];
    for (const raw of this.cohortForm.controls.ranges.value
      .split('\n')
      .map((x) => x.trim())
      .filter(Boolean)) {
      const m = /^(\d+)\s*-\s*(\d+|\*)$/.exec(raw);
      if (!m) {
        this.message.error(`Khoảng khóa học không hợp lệ: ${raw}`);
        return;
      }
      rows.push({
        ruleSetId: id,
        khoaHocTu: Number(m[1]),
        khoaHocDen: m[2] === '*' ? null : Number(m[2]),
      });
    }
    this.api
      .saveRuleSetCohorts(id, rows)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.message.success('Đã gán khóa học.');
          this.taiKhoaHoc(id);
        },
      });
  }
  protected luuThamSoBoMon(): void {
    const body = this.departmentForm.getRawValue() as ThamSoBoMonRequest;
    this.api
      .saveThamSoBoMon(body)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.message.success('Đã lưu tham số bộ môn.') });
  }
  protected taiThamSoBoMon(): void {
    const { boMonId, ruleSetId } = this.departmentForm.getRawValue();
    if (!boMonId || !ruleSetId) return;
    this.api
      .thamSoBoMon(ruleSetId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((rows) => {
        const item = rows.find((x) => x.boMonId === boMonId);
        if (!item) {
          this.message.info('Chưa có tham số cho cặp bộ môn/RuleSet này.');
          return;
        }
        this.departmentForm.patchValue(item);
      });
  }
  protected luuThamSoDaoVan(): void {
    const value = this.plagiarismForm.getRawValue();
    const body: ThamSoDaoVanRequest = { ...value, ruleSetId: value.ruleSetId || null };
    this.api
      .saveThamSoDaoVan(body)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: () => this.message.success('Đã lưu tham số đạo văn.') });
  }
  protected taiThamSoDaoVan(): void {
    const { khoaId, chuongTrinh } = this.plagiarismForm.getRawValue();
    if (!khoaId) return;
    this.api
      .thamSoDaoVan(khoaId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((rows) => {
        const item = rows.find((x) => x.chuongTrinh === chuongTrinh);
        if (!item) {
          this.message.info('Chưa có tham số đạo văn cho khoa/chương trình này.');
          return;
        }
        this.plagiarismForm.patchValue({
          ruleSetId: item.ruleSetId ?? 0,
          bat: item.bat,
          nguongPhanTram: item.nguongPhanTram,
        });
      });
  }
  protected moForm(item?: RuleSetItem): void {
    if (item?.daSuDung) return;
    this.editing.set(item?.id ?? null);
    this.form.reset({
      maRuleSet: item?.maRuleSet ?? '',
      tenRuleSet: item?.tenRuleSet ?? '',
      canCuPhapLy: item?.canCuPhapLy ?? '',
      maxTCChuaTichLuy: item?.maxTCChuaTichLuy ?? 10,
      gpaBaoVeMin: item?.gpaBaoVeMin ?? 2,
      gpaTotNghiepMin: item?.gpaTotNghiepMin ?? 2,
      diemDatDATN: item?.diemDatDATN ?? 5.5,
      trongSoQT: item?.trongSoQT ?? 0.4,
      heSoThoiGianToiDa: item?.heSoThoiGianToiDa ?? 2,
      minTVHoiDong: item?.minTVHoiDong ?? 3,
      maxTVHoiDong: item?.maxTVHoiDong ?? 5,
      nguongHaHangHocLaiPct: item?.nguongHaHangHocLaiPct ?? 0,
      haHangKhiKyLuat: item?.haHangKhiKyLuat ?? false,
      hieuLucTu: item?.hieuLucTu ?? '2026-01-01',
      hieuLucDen: item?.hieuLucDen ?? '',
    });
    this.drawer.set(true);
  }
  protected luu(): void {
    const value = this.form.getRawValue();
    const body: RuleSetRequest = { ...value, hieuLucDen: value.hieuLucDen || null };
    this.api
      .saveRuleSet(this.editing(), body)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.drawer.set(false);
          this.message.success('Đã lưu RuleSet.');
          this.tai();
          this.leftId.set(result.id);
        },
      });
  }
  protected nhanBan(item: RuleSetItem): void {
    this.api
      .cloneRuleSet(item.id, `${item.maRuleSet}-V2`, `${item.tenRuleSet} (bản sao)`)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.message.success('Đã tạo phiên bản mới.');
          this.tai();
          this.leftId.set(result.id);
        },
      });
  }
  private taiKhoaHoc(id: number): void {
    this.api
      .ruleSetCohorts(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((rows) => {
        this.cohorts.update((current) => ({ ...current, [id]: rows }));
        if (this.leftId() === id)
          this.cohortForm.controls.ranges.setValue(
            rows.map((x) => `${x.khoaHocTu}-${x.khoaHocDen ?? '*'}`).join('\n'),
          );
      });
  }
}
