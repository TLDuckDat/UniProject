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
import { HttpErrorResponse } from '@angular/common/http';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormArray,
  FormsModule,
  FormControl,
  FormGroup,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzBreadCrumbModule } from 'ng-zorro-antd/breadcrumb';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCheckboxModule } from 'ng-zorro-antd/checkbox';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { GioiHanTepService } from '../../shared/tep/gioi-han-tep.service';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { NzSwitchModule } from 'ng-zorro-antd/switch';
import {
  Subject,
  catchError,
  debounceTime,
  distinctUntilChanged,
  of,
  startWith,
  switchMap,
} from 'rxjs';

import type { ChucDanhHoiDong } from '../../api/models/chuc-danh-hoi-dong';
import type { DanhMucItem } from '../../api/models/danh-muc-item';
import type { HinhThucBaoVe } from '../../api/models/hinh-thuc-bao-ve';
import type { HoiDongItem } from '../../api/models/hoi-dong-item';
import type { TrangThaiHoiDong } from '../../api/models/trang-thai-hoi-dong';
import { DanhMucService } from '../../api/services/danh-muc.service';
import { HoiDongService } from '../../api/services/hoi-dong.service';
import { TepDinhKemService } from '../../api/services/tep-dinh-kem.service';
import { CoQuyenDirective } from '../../shared/directives/co-quyen.directive';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';

const NHAN_CHUC_DANH: Record<ChucDanhHoiDong, string> = {
  ChuTich: 'Chủ tịch',
  ThuKy: 'Thư ký',
  UyVien: 'Ủy viên',
};

const NHAN_TRANG_THAI: Record<TrangThaiHoiDong, string> = {
  Nhap: 'Đề xuất (chưa có QĐ)',
  DaDuyet: 'Đã có QĐ thành lập',
  DaMoPhien: 'Đã mở phiên',
  DaChot: 'Đã chốt',
};

/** Trực tuyến (E08): ≥ 3 thành viên, tất cả đồng ý, có link ghi hình. Chỉ hiển thị – server là nguồn chuẩn. */
export function trucTuyenChuaDu(hd: HoiDongItem): string[] {
  if (hd.hinhThuc !== 'TrucTuyen') return [];
  const hieuLuc = hd.thanhViens.filter((t) => t.dangHieuLuc);
  const thieu: string[] = [];
  if (hieuLuc.length < 3) thieu.push('Cần ít nhất 3 thành viên');
  if (hieuLuc.some((t) => t.dongYTrucTuyen !== true))
    thieu.push('Chưa đủ thành viên đồng ý trực tuyến');
  if (!hd.linkGhiHinh) thieu.push('Chưa có link ghi hình');
  return thieu;
}

/** Thông báo lỗi từ ProblemDetails (mã nghiệp vụ UPM_* kèm nội dung tiếng Việt). */
export function thongBaoLoi(e: unknown): string {
  if (e instanceof HttpErrorResponse) {
    const body = e.error as { detail?: string; title?: string } | null;
    return body?.detail ?? body?.title ?? 'Không thực hiện được. Thử lại sau.';
  }
  return 'Không thực hiện được. Thử lại sau.';
}

type ThanhVienForm = FormGroup<{
  giangVienId: FormControl<number | null>;
  chucDanh: FormControl<ChucDanhHoiDong>;
}>;

/**
 * Hội đồng bảo vệ của đợt: danh sách, đề xuất (Lãnh đạo Khoa), ghi nhận QĐ thành lập (Phòng ĐT),
 * trực tuyến (xác nhận đồng ý, link ghi hình), thay thành viên (E04).
 */
@Component({
  selector: 'app-hoi-dong-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    CoQuyenDirective,
    NzAlertModule,
    NzBreadCrumbModule,
    NzButtonModule,
    NzCheckboxModule,
    NzDrawerModule,
    NzFormModule,
    NzInputModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
    NzSwitchModule,
    HuongDanNoteComponent,
  ],
  template: `
    <nz-breadcrumb>
      <nz-breadcrumb-item><a routerLink="/dot-datn">Đợt ĐATN</a></nz-breadcrumb-item>
      <nz-breadcrumb-item
        ><a [routerLink]="['/dot-datn', id()]">Chi tiết đợt</a></nz-breadcrumb-item
      >
      <nz-breadcrumb-item>Hội đồng bảo vệ</nz-breadcrumb-item>
    </nz-breadcrumb>

    <section class="head">
      <h1>Hội đồng bảo vệ</h1>
      <button *coQuyen="'HoiDong.DeXuat'" nz-button nzType="primary" (click)="moTaoHd()">
        Đề xuất Hội đồng
      </button>
    </section>

    <app-huong-dan-note muc="hoi-dong" />

    <nz-table #tb [nzData]="dsHd()" [nzShowPagination]="false" nzSize="middle">
      <thead>
        <tr>
          <th>Mã HĐ</th>
          <th>Tên</th>
          <th>Hình thức</th>
          <th>Trạng thái</th>
          <th>QĐ thành lập</th>
          <th></th>
        </tr>
      </thead>
      <tbody>
        @for (h of tb.data; track h.id) {
          <tr [class.chon]="hdChon()?.id === h.id">
            <td>{{ h.maHD }}</td>
            <td>{{ h.tenHD }}</td>
            <td>{{ h.hinhThuc === 'TrucTuyen' ? 'Trực tuyến' : 'Trực tiếp' }}</td>
            <td>{{ nhanTrangThai(h.trangThai) }}</td>
            <td>{{ h.soQuyetDinh ?? '—' }}</td>
            <td><button nz-button nzType="link" (click)="chonHd(h)">Chi tiết</button></td>
          </tr>
        } @empty {
          <tr>
            <td colspan="6">Chưa có Hội đồng nào trong đợt.</td>
          </tr>
        }
      </tbody>
    </nz-table>

    @if (hdChon(); as h) {
      <section class="chi-tiet">
        <h2>{{ h.maHD }} – {{ h.tenHD }}</h2>

        @for (c of h.canhBao; track $index) {
          <nz-alert nzType="warning" nzShowIcon [nzMessage]="c" />
        }
        @for (k of h.kiemTra; track k.maLuat) {
          @if (!k.dat) {
            <nz-alert nzType="error" nzShowIcon [nzMessage]="k.lyDo" />
          }
        }

        <nz-table [nzData]="h.thanhViens" [nzShowPagination]="false" nzSize="small">
          <thead>
            <tr>
              <th>Chức danh</th>
              <th>Họ tên</th>
              <th>Hiệu lực</th>
              @if (h.hinhThuc === 'TrucTuyen') {
                <th>Đồng ý trực tuyến</th>
              }
            </tr>
          </thead>
          <tbody>
            @for (t of h.thanhViens; track t.id) {
              <tr>
                <td>{{ nhanChucDanh(t.chucDanh) }}</td>
                <td>{{ t.hoTen }}</td>
                <td>
                  @if (t.dangHieuLuc) {
                    <nz-tag nzColor="green">Hiệu lực</nz-tag>
                  } @else {
                    <nz-tag>Đã thay thế</nz-tag>
                  }
                </td>
                @if (h.hinhThuc === 'TrucTuyen') {
                  <td>
                    @if (t.dongYTrucTuyen === true) {
                      <nz-tag nzColor="green">Đồng ý</nz-tag>
                    } @else if (t.dongYTrucTuyen === false) {
                      <nz-tag nzColor="red">Không đồng ý</nz-tag>
                    } @else {
                      <nz-tag>Chưa trả lời</nz-tag>
                    }
                  </td>
                }
              </tr>
            }
          </tbody>
        </nz-table>

        @if (h.hinhThuc === 'TrucTuyen') {
          <h3>Bảo vệ trực tuyến</h3>
          @for (thieu of trucTuyenThieu(); track thieu) {
            <nz-alert nzType="info" nzShowIcon [nzMessage]="thieu" />
          }
          <p>Link ghi hình: {{ h.linkGhiHinh ?? 'chưa có' }}</p>
          <button *coQuyen="'HoiDong.DeXuat'" nz-button (click)="moTrucTuyen()">
            Cập nhật xác nhận / link
          </button>
        }

        <div class="hanh-dong">
          @if (h.trangThai === 'Nhap') {
            <button
              *coQuyen="'QuyetDinh.GhiNhan'"
              nz-button
              nzType="primary"
              (click)="moQuyetDinh()"
            >
              Ghi nhận QĐ thành lập
            </button>
            <!-- Đề xuất còn nháp: Lãnh đạo Khoa sửa mã/tên và thay thành viên (không cần QĐ). -->
            <button *coQuyen="'HoiDong.DeXuat'" nz-button (click)="moSua()">Sửa đề xuất</button>
            <button *coQuyen="'HoiDong.DeXuat'" nz-button (click)="moThayThanhVien()">
              Thay thành viên
            </button>
          } @else if (h.trangThai !== 'DaChot') {
            <!-- Đã có QĐ: thay thành viên cần QĐ thay thế – chỉ Phòng ĐT (QuyetDinh.GhiNhan). -->
            <button *coQuyen="'QuyetDinh.GhiNhan'" nz-button (click)="moThayThanhVien()">
              Thay thành viên
            </button>
          }
        </div>
      </section>
    }

    <!-- Sửa đề xuất Hội đồng (nháp): Lãnh đạo Khoa -->
    <nz-drawer
      [nzVisible]="drawerSua()"
      nzTitle="Sửa đề xuất Hội đồng"
      [nzWidth]="420"
      (nzOnClose)="drawerSua.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form nz-form nzLayout="vertical" [formGroup]="formSua" (ngSubmit)="luuSua()">
          <nz-form-item>
            <nz-form-label nzRequired nzFor="sua-ma-hd">Mã Hội đồng</nz-form-label>
            <nz-form-control nzErrorTip="Mã từ 1 đến 20 ký tự.">
              <input nz-input id="sua-ma-hd" formControlName="maHD" maxlength="20" />
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired nzFor="sua-ten-hd">Tên Hội đồng</nz-form-label>
            <nz-form-control nzErrorTip="Tên từ 1 đến 200 ký tự.">
              <input nz-input id="sua-ten-hd" formControlName="tenHD" maxlength="200" />
            </nz-form-control>
          </nz-form-item>
          <div class="hanh-dong">
            <button nz-button type="button" (click)="drawerSua.set(false)">Hủy</button>
            <button
              nz-button
              nzType="primary"
              type="submit"
              [disabled]="formSua.invalid || dangLuu()"
            >
              Lưu
            </button>
          </div>
        </form>
      </ng-container>
    </nz-drawer>

    <!-- Đề xuất Hội đồng -->
    <nz-drawer
      [nzVisible]="drawerTao()"
      nzTitle="Đề xuất Hội đồng bảo vệ"
      [nzWidth]="640"
      (nzOnClose)="drawerTao.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form nz-form [formGroup]="formTao" (ngSubmit)="taoHd()">
          @if (formLoi(); as loi) {
            <nz-alert nzType="error" nzShowIcon [nzMessage]="loi" />
          }
          <nz-form-item
            ><nz-form-label>Mã HĐ (tự tăng nếu để trống)</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                formControlName="maHD"
                maxlength="20"
                placeholder="Tự động tăng nếu để trống (VD: HD001)" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label nzRequired>Tên HĐ</nz-form-label
            ><nz-form-control><input nz-input formControlName="tenHD" /></nz-form-control
          ></nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Khoa</nz-form-label>
            <nz-form-control>
              <nz-select
                formControlName="khoaId"
                [nzDropdownMatchSelectWidth]="false"
                nzPlaceHolder="Chọn khoa"
              >
                @for (k of dsKhoa(); track k.id) {
                  <nz-option [nzValue]="k.id" [nzLabel]="k.ten" />
                }
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Hình thức</nz-form-label>
            <nz-form-control>
              <nz-select formControlName="hinhThuc" [nzDropdownMatchSelectWidth]="false">
                <nz-option nzValue="TrucTiep" nzLabel="Trực tiếp" />
                <nz-option nzValue="TrucTuyen" nzLabel="Trực tuyến" />
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          @if (formTao.controls.hinhThuc.value === 'TrucTuyen') {
            <nz-form-item
              ><nz-form-label>Link ghi hình</nz-form-label
              ><nz-form-control><input nz-input formControlName="linkGhiHinh" /></nz-form-control
            ></nz-form-item>
          }
          <h4>Thành viên</h4>
          @for (tv of thanhViens.controls; track $index; let i = $index) {
            <div class="tv-row" [formGroup]="tv">
              <nz-select
                class="tv-gv"
                formControlName="giangVienId"
                nzPlaceHolder="Chọn giảng viên"
                nzShowSearch
                nzServerSearch
                [nzDropdownMatchSelectWidth]="false"
                (nzOnSearch)="gvTim$.next($event)"
              >
                @for (g of dsGv(); track g.id) {
                  <nz-option [nzValue]="g.id" [nzLabel]="g.ma + ' – ' + g.ten" />
                }
              </nz-select>
              <nz-select
                class="tv-role"
                formControlName="chucDanh"
                [nzDropdownMatchSelectWidth]="false"
              >
                <nz-option nzValue="ChuTich" nzLabel="Chủ tịch" />
                <nz-option nzValue="ThuKy" nzLabel="Thư ký" />
                <nz-option nzValue="UyVien" nzLabel="Ủy viên" />
              </nz-select>
              <button nz-button nzType="link" nzDanger type="button" (click)="boThanhVien(i)">
                Bỏ
              </button>
            </div>
          }
          <button nz-button type="button" (click)="themThanhVien()">+ Thêm thành viên</button>
          <div class="hanh-dong">
            <button nz-button type="button" (click)="drawerTao.set(false)">Hủy</button>
            <button
              nz-button
              nzType="primary"
              type="submit"
              [disabled]="formTao.invalid || dangLuu()"
            >
              Lưu đề xuất
            </button>
          </div>
        </form>
      </ng-container>
    </nz-drawer>

    <!-- Ghi nhận QĐ thành lập -->
    <nz-drawer
      [nzVisible]="drawerQd()"
      nzTitle="Ghi nhận QĐ thành lập"
      [nzWidth]="520"
      (nzOnClose)="drawerQd.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form nz-form [formGroup]="formQd" (ngSubmit)="ghiNhanQd()">
          @if (formLoi(); as loi) {
            <nz-alert nzType="error" nzShowIcon [nzMessage]="loi" />
          }
          <nz-form-item
            ><nz-form-label>Số QĐ (tự tăng nếu để trống)</nz-form-label
            ><nz-form-control
              ><input
                nz-input
                formControlName="soQuyetDinh"
                maxlength="50"
                placeholder="Tự động tăng nếu để trống (VD: QD001)" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label nzRequired>Ngày ký</nz-form-label
            ><nz-form-control
              ><input nz-input type="date" formControlName="ngayKy" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>Người ký</nz-form-label
            ><nz-form-control><input nz-input formControlName="nguoiKy" /></nz-form-control
          ></nz-form-item>
          <nz-form-item
            ><nz-form-label>File scan (PDF/DOCX)</nz-form-label
            ><nz-form-control
              ><input
                type="file"
                accept=".pdf,.docx"
                (change)="chonFile($event)" /></nz-form-control
          ></nz-form-item>
          <div class="hanh-dong">
            <button nz-button type="button" (click)="drawerQd.set(false)">Hủy</button>
            <button
              nz-button
              nzType="primary"
              type="submit"
              [disabled]="formQd.invalid || dangLuu()"
            >
              Ghi nhận
            </button>
          </div>
        </form>
      </ng-container>
    </nz-drawer>

    <!-- Thay thành viên (E04) -->
    <nz-drawer
      [nzVisible]="drawerThay()"
      nzTitle="Thay thành viên"
      [nzWidth]="480"
      (nzOnClose)="drawerThay.set(false)"
    >
      <ng-container *nzDrawerContent>
        <form nz-form [formGroup]="formThay" (ngSubmit)="thayThanhVien()">
          @if (formLoi(); as loi) {
            <nz-alert nzType="error" nzShowIcon [nzMessage]="loi" />
          }
          <nz-form-item>
            <nz-form-label nzRequired>Thành viên bị thay</nz-form-label>
            <nz-form-control>
              <nz-select formControlName="thanhVienId" [nzDropdownMatchSelectWidth]="false">
                @for (t of thanhVienHieuLuc(); track t.id) {
                  <nz-option
                    [nzValue]="t.id"
                    [nzLabel]="nhanChucDanh(t.chucDanh) + ' – ' + t.hoTen"
                  />
                }
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>GV thay thế</nz-form-label>
            <nz-form-control>
              <nz-select
                formControlName="giangVienMoiId"
                nzShowSearch
                nzServerSearch
                [nzDropdownMatchSelectWidth]="false"
                nzPlaceHolder="Chọn giảng viên thay thế"
                (nzOnSearch)="gvTim$.next($event)"
              >
                @for (g of dsGv(); track g.id) {
                  <nz-option [nzValue]="g.id" [nzLabel]="g.ma + ' – ' + g.ten" />
                }
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item
            ><nz-form-label nzRequired>Lý do</nz-form-label
            ><nz-form-control><input nz-input formControlName="lyDo" /></nz-form-control
          ></nz-form-item>
          @if (hdChon()?.quyetDinhId) {
            <p class="hint">
              Hội đồng đã có QĐ: cần ngày ký QĐ thay thế (số QĐ tự tăng nếu để trống).
            </p>
            <nz-form-item
              ><nz-form-label>Số QĐ thay thế (tự tăng nếu để trống)</nz-form-label
              ><nz-form-control
                ><input
                  nz-input
                  formControlName="soQuyetDinh"
                  maxlength="50"
                  placeholder="Tự động tăng nếu để trống (VD: QD001)" /></nz-form-control
            ></nz-form-item>
            <nz-form-item
              ><nz-form-label nzRequired>Ngày ký</nz-form-label
              ><nz-form-control
                ><input nz-input type="date" formControlName="ngayKy" /></nz-form-control
            ></nz-form-item>
            <nz-form-item
              ><nz-form-label>File scan</nz-form-label
              ><nz-form-control
                ><input
                  type="file"
                  accept=".pdf,.docx"
                  (change)="chonFile($event)" /></nz-form-control
            ></nz-form-item>
          }
          <div class="hanh-dong">
            <button nz-button type="button" (click)="drawerThay.set(false)">Hủy</button>
            <button
              nz-button
              nzType="primary"
              type="submit"
              [disabled]="formThay.invalid || dangLuu()"
            >
              Thay
            </button>
          </div>
        </form>
      </ng-container>
    </nz-drawer>

    <!-- Xác nhận trực tuyến -->
    <nz-drawer
      [nzVisible]="drawerTrucTuyen()"
      nzTitle="Xác nhận bảo vệ trực tuyến"
      [nzWidth]="480"
      (nzOnClose)="drawerTrucTuyen.set(false)"
    >
      <ng-container *nzDrawerContent>
        @if (hdChon(); as h) {
          @if (formLoi(); as loi) {
            <nz-alert nzType="error" nzShowIcon [nzMessage]="loi" />
          }
          <nz-form-item
            ><nz-form-label>Link ghi hình</nz-form-label
            ><nz-form-control><input nz-input [formControl]="linkCtl" /></nz-form-control
          ></nz-form-item>
          @for (t of h.thanhViens; track t.id) {
            @if (t.dangHieuLuc) {
              <div class="dong-y">
                <nz-switch [ngModel]="dongY()[t.id] === true" (ngModelChange)="dat(t.id, $event)" />
                <span>{{ nhanChucDanh(t.chucDanh) }} – {{ t.hoTen }} đồng ý</span>
              </div>
            }
          }
          <div class="hanh-dong">
            <button nz-button type="button" (click)="drawerTrucTuyen.set(false)">Hủy</button>
            <button nz-button nzType="primary" (click)="luuTrucTuyen()" [disabled]="dangLuu()">
              Lưu
            </button>
          </div>
        }
      </ng-container>
    </nz-drawer>
  `,
  styles: [
    `
      .head,
      .hanh-dong {
        display: flex;
        justify-content: space-between;
        align-items: center;
        gap: 8px;
        margin: 12px 0;
      }
      .chi-tiet {
        margin-top: 16px;
      }
      .chon {
        background: #f0f7ff;
      }
      .tv-row {
        display: flex;
        align-items: center;
        gap: 8px;
        margin-bottom: 8px;
      }
      .tv-gv {
        flex: 1 1 260px;
        min-width: 240px;
      }
      .tv-role {
        flex: 0 0 128px;
        width: 128px;
      }
      .hint {
        color: rgba(0, 0, 0, 0.45);
      }
    `,
  ],
})
export class HoiDongPage implements OnInit {
  readonly id = input.required<number, unknown>({ transform: numberAttribute });

  private readonly hdApi = inject(HoiDongService);
  private readonly dmApi = inject(DanhMucService);
  private readonly tepApi = inject(TepDinhKemService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly gioiHanTep = inject(GioiHanTepService);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly nhanChucDanh = (c: ChucDanhHoiDong) => NHAN_CHUC_DANH[c];
  protected readonly nhanTrangThai = (t: TrangThaiHoiDong) => NHAN_TRANG_THAI[t];

  readonly dsHd = signal<HoiDongItem[]>([]);
  readonly hdChon = signal<HoiDongItem | null>(null);
  readonly dsGv = signal<{ id: number; ma: string; ten: string }[]>([]);
  readonly dsKhoa = signal<{ id: number; ten: string }[]>([]);
  readonly drawerTao = signal(false);
  readonly drawerQd = signal(false);
  readonly drawerThay = signal(false);
  readonly drawerTrucTuyen = signal(false);
  readonly drawerSua = signal(false);
  readonly dangLuu = signal(false);
  readonly formLoi = signal<string | null>(null);
  readonly fileScanId = signal<number | null>(null);
  readonly dongY = signal<Record<number, boolean>>({});

  readonly trucTuyenThieu = computed(() => {
    const h = this.hdChon();
    return h ? trucTuyenChuaDu(h) : [];
  });
  readonly thanhVienHieuLuc = computed(() =>
    (this.hdChon()?.thanhViens ?? []).filter((t) => t.dangHieuLuc),
  );

  readonly formTao = this.fb.group({
    maHD: this.fb.control('', [Validators.maxLength(20)]),
    tenHD: this.fb.control('', [Validators.required, Validators.maxLength(200)]),
    khoaId: this.fb.control(0, [Validators.min(1)]),
    hinhThuc: this.fb.control<HinhThucBaoVe>('TrucTiep'),
    linkGhiHinh: this.fb.control(''),
  });
  readonly thanhViens: FormArray<ThanhVienForm> = this.fb.array<ThanhVienForm>([]);

  readonly formSua = this.fb.group({
    maHD: this.fb.control('', [Validators.required, Validators.maxLength(20)]),
    tenHD: this.fb.control('', [Validators.required, Validators.maxLength(200)]),
  });

  readonly formQd = this.fb.group({
    soQuyetDinh: this.fb.control('', [Validators.maxLength(50)]),
    ngayKy: this.fb.control('', [Validators.required]),
    nguoiKy: this.fb.control(''),
  });

  readonly formThay = this.fb.group({
    thanhVienId: this.fb.control(0, [Validators.min(1)]),
    giangVienMoiId: this.fb.control(0, [Validators.min(1)]),
    lyDo: this.fb.control('', [Validators.required]),
    soQuyetDinh: this.fb.control(''),
    ngayKy: this.fb.control(''),
  });

  readonly linkCtl = this.fb.control('');

  /** Tìm giảng viên phía server (nzServerSearch): gõ để lọc, debounce 300 ms, mỗi lần chỉ lấy 20 dòng. */
  readonly gvTim$ = new Subject<string>();
  /** Giảng viên đã từng tải: giữ nhãn của mục đang chọn khi danh sách tìm kiếm đổi. */
  private readonly gvDaBiet = new Map<number, { id: number; ma: string; ten: string }>();

  private gopGv(items: DanhMucItem[]): { id: number; ma: string; ten: string }[] {
    for (const g of items) this.gvDaBiet.set(g.id, { id: g.id, ma: g.ma, ten: g.ten });
    const kq = items.map((g) => ({ id: g.id, ma: g.ma, ten: g.ten }));
    const coTrong = new Set(kq.map((g) => g.id));
    for (const id of this.gvDangChon()) {
      const cu = this.gvDaBiet.get(id);
      if (cu && !coTrong.has(id)) kq.push(cu);
    }
    return kq;
  }

  private gvDangChon(): number[] {
    const ids = [
      ...this.thanhViens.controls.map((c) => c.controls.giangVienId.value),
      this.formThay.controls.giangVienMoiId.value,
    ];
    return ids.filter((id): id is number => typeof id === 'number' && id > 0);
  }

  ngOnInit(): void {
    this.taiDanhSach();
    this.gvTim$
      .pipe(
        debounceTime(300),
        startWith(''),
        distinctUntilChanged(),
        switchMap((q) =>
          this.dmApi
            .apiV1DanhMucLoaiGet({ loai: 'giang-vien', q: q || undefined, pageSize: 20 })
            .pipe(
              catchError(() => of({ items: [] as DanhMucItem[], page: 1, pageSize: 0, total: 0 })),
            ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((r) => this.dsGv.set(this.gopGv(r.items)));
    this.dmApi
      .apiV1DanhMucLoaiGet({ loai: 'khoa', pageSize: 200 })
      .pipe(
        catchError(() => of({ items: [] as DanhMucItem[], page: 1, pageSize: 0, total: 0 })),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((r) => this.dsKhoa.set(r.items.map((k) => ({ id: k.id, ten: k.ten }))));
  }

  taiDanhSach(): void {
    this.hdApi
      .hoiDongDanhSach({ dotId: this.id() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => {
        this.dsHd.set(ds);
        const dangChon = this.hdChon();
        this.hdChon.set(dangChon ? (ds.find((h) => h.id === dangChon.id) ?? null) : null);
      });
  }

  chonHd(h: HoiDongItem): void {
    this.hdChon.set(h);
    this.dongY.set(Object.fromEntries(h.thanhViens.map((t) => [t.id, t.dongYTrucTuyen === true])));
  }

  moTaoHd(): void {
    this.formTao.reset({ maHD: '', tenHD: '', hinhThuc: 'TrucTiep', linkGhiHinh: '' });
    this.thanhViens.clear();
    this.themThanhVien();
    this.themThanhVien();
    this.themThanhVien();
    this.formLoi.set(null);
    this.drawerTao.set(true);
  }

  themThanhVien(): void {
    this.thanhViens.push(
      this.fb.group({
        giangVienId: this.fb.control<number | null>(null),
        chucDanh: this.fb.control<ChucDanhHoiDong>('UyVien'),
      }) as ThanhVienForm,
    );
  }

  boThanhVien(i: number): void {
    this.thanhViens.removeAt(i);
  }

  taoHd(): void {
    if (this.formTao.invalid) return;
    const v = this.formTao.getRawValue();
    const tv = this.thanhViens.getRawValue().filter((x) => x.giangVienId !== null);
    this.dangLuu.set(true);
    this.hdApi
      .hoiDongTao({
        dotId: this.id(),
        body: {
          maHD: v.maHD.trim(),
          tenHD: v.tenHD.trim(),
          khoaId: v.khoaId,
          hinhThuc: v.hinhThuc,
          linkGhiHinh: v.hinhThuc === 'TrucTuyen' ? v.linkGhiHinh : null,
          thanhViens: tv.map((x) => ({
            giangVienId: x.giangVienId as number,
            chucDanh: x.chucDanh,
          })),
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hd) => {
          this.dangLuu.set(false);
          this.drawerTao.set(false);
          // Cảnh báo (GV khác cơ sở) và kiểm E01 được trả về cùng HĐ – hiện sau khi lưu.
          for (const c of hd.canhBao) this.message.warning(c);
          this.message.success('Đã đề xuất Hội đồng.');
          this.taiDanhSach();
          this.chonHd(hd);
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.formLoi.set(thongBaoLoi(e));
        },
      });
  }

  moQuyetDinh(): void {
    this.formQd.reset({ soQuyetDinh: '', ngayKy: '', nguoiKy: '' });
    this.fileScanId.set(null);
    this.formLoi.set(null);
    this.drawerQd.set(true);
  }

  ghiNhanQd(): void {
    const h = this.hdChon();
    if (!h || this.formQd.invalid) return;
    const v = this.formQd.getRawValue();
    this.dangLuu.set(true);
    this.hdApi
      .hoiDongGhiNhanQuyetDinh({
        id: h.id,
        body: {
          soQuyetDinh: v.soQuyetDinh.trim(),
          ngayKy: v.ngayKy,
          nguoiKy: v.nguoiKy || null,
          fileScanId: this.fileScanId(),
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerQd.set(false);
          this.message.success('Đã ghi nhận QĐ thành lập.');
          this.taiDanhSach();
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.formLoi.set(thongBaoLoi(e));
        },
      });
  }

  moThayThanhVien(): void {
    this.formThay.reset({
      thanhVienId: 0,
      giangVienMoiId: 0,
      lyDo: '',
      soQuyetDinh: '',
      ngayKy: '',
    });
    this.fileScanId.set(null);
    this.formLoi.set(null);
    this.drawerThay.set(true);
  }

  thayThanhVien(): void {
    const h = this.hdChon();
    if (!h || this.formThay.invalid) return;
    const v = this.formThay.getRawValue();
    this.dangLuu.set(true);
    this.hdApi
      .hoiDongThayThanhVien({
        id: h.id,
        body: {
          thanhVienId: v.thanhVienId,
          giangVienMoiId: v.giangVienMoiId,
          lyDo: v.lyDo.trim(),
          soQuyetDinh: h.quyetDinhId ? v.soQuyetDinh : null,
          ngayKy: h.quyetDinhId ? v.ngayKy : null,
          fileScanId: h.quyetDinhId ? this.fileScanId() : null,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerThay.set(false);
          this.message.success('Đã thay thành viên.');
          this.taiDanhSach();
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.formLoi.set(thongBaoLoi(e));
        },
      });
  }

  /** Lãnh đạo Khoa sửa mã/tên đề xuất Hội đồng còn nháp (server chặn khi đã có QĐ). */
  moSua(): void {
    const h = this.hdChon();
    if (!h) return;
    this.formSua.reset({ maHD: h.maHD, tenHD: h.tenHD });
    this.drawerSua.set(true);
  }

  luuSua(): void {
    const h = this.hdChon();
    if (!h || this.formSua.invalid) return;
    const v = this.formSua.getRawValue();
    this.dangLuu.set(true);
    this.hdApi
      .hoiDongSua({ id: h.id, body: { maHD: v.maHD.trim(), tenHD: v.tenHD.trim() } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (hd) => {
          this.dangLuu.set(false);
          this.drawerSua.set(false);
          this.message.success('Đã sửa đề xuất Hội đồng.');
          this.taiDanhSach();
          this.chonHd(hd);
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.message.error(thongBaoLoi(e));
        },
      });
  }

  moTrucTuyen(): void {
    const h = this.hdChon();
    if (!h) return;
    this.linkCtl.setValue(h.linkGhiHinh ?? '');
    this.formLoi.set(null);
    this.drawerTrucTuyen.set(true);
  }

  dat(thanhVienId: number, dongY: boolean): void {
    this.dongY.update((m) => ({ ...m, [thanhVienId]: dongY }));
  }

  luuTrucTuyen(): void {
    const h = this.hdChon();
    if (!h) return;
    this.dangLuu.set(true);
    this.hdApi
      .hoiDongCauHinhTrucTuyen({
        id: h.id,
        body: {
          hinhThuc: 'TrucTuyen',
          linkGhiHinh: this.linkCtl.value || null,
          thanhViens: h.thanhViens
            .filter((t) => t.dangHieuLuc)
            .map((t) => ({ thanhVienId: t.id, dongY: this.dongY()[t.id] === true })),
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangLuu.set(false);
          this.drawerTrucTuyen.set(false);
          this.taiDanhSach();
        },
        error: (e: unknown) => {
          this.dangLuu.set(false);
          this.formLoi.set(thongBaoLoi(e));
        },
      });
  }

  /** Tải file scan lên kho (PDF/DOCX), giữ id để gắn vào QĐ hoặc QĐ thay thế. */
  chonFile(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    // Kiểm dung lượng TRƯỚC khi tải lên (Phần 15.4): vượt thì báo kèm giới hạn và không gửi.
    this.gioiHanTep
      .kiemFile(file, 'TaiLieuKhac')
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((loi) => {
        if (loi) {
          this.formLoi.set(loi);
          input.value = '';
          return;
        }
        this.tepApi
          .tepTaiLen({ body: { File: file } })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: (r) => this.fileScanId.set(r.tepId),
            error: (e: unknown) => this.formLoi.set(thongBaoLoi(e)),
          });
      });
  }
}
