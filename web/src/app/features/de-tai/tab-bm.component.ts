import { DatePipe } from '@angular/common';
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
import {
  FormControl,
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzCheckboxModule } from 'ng-zorro-antd/checkbox';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzEmptyModule } from 'ng-zorro-antd/empty';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzPopconfirmModule } from 'ng-zorro-antd/popconfirm';
import { NzProgressModule } from 'ng-zorro-antd/progress';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, forkJoin, of } from 'rxjs';

import type { DeTaiItem } from '../../api/models/de-tai-item';
import type { DonDieuChinhItem } from '../../api/models/don-dieu-chinh-item';
import type { GoiYPhanCongItem } from '../../api/models/goi-y-phan-cong-item';
import type { PhanCongHoSoItem } from '../../api/models/phan-cong-ho-so-item';
import type { PhanCongLichSuItem } from '../../api/models/phan-cong-lich-su-item';
import type { TaiGiangVienItem } from '../../api/models/tai-giang-vien-item';
import { DeTaiService } from '../../api/services/de-tai.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import {
  LOAI_DE_TAI_LUA_CHON,
  nhanLoaiDeTai,
  nhanLoaiDon,
  nhanMucTai,
  nhanTrangThaiDeTai,
  nhanVaiTro,
  tyLeTai,
} from './de-tai-nhan';

/** Lựa chọn phân công nháp của một hồ sơ (chưa ghi cho đến khi bấm Xác nhận). */
interface LuaChonPhanCong {
  gvhd: number | null;
  gvdd: number | null;
  dongHd: number[];
  vuotQuota: boolean;
}

const MAC_DINH_LUA_CHON: LuaChonPhanCong = {
  gvhd: null,
  gvdd: null,
  dongHd: [],
  vuotQuota: false,
};

export type PhanMucBm = 'duyet' | 'phan-cong' | 'don' | 'tai';

/**
 * Tab Trưởng Bộ môn:
 * Chia 4 phân mục điều hướng có huy hiệu đếm việc thay vì cuộn một trang quá dài:
 * 1. Duyệt đề tài (kèm nút duyệt nhanh hàng loạt đề tài hợp lệ)
 * 2. Phân công GVHD & GVĐD (kèm thanh tóm tắt tải GV và xác nhận lưu tất cả gợi ý hàng loạt)
 * 3. Đơn đổi GVHD / đổi đề tài
 * 4. Chi tiết tải Giảng viên
 */
@Component({
  selector: 'app-tab-bm',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    FormsModule,
    ReactiveFormsModule,
    NzAlertModule,
    NzButtonModule,
    NzCheckboxModule,
    NzDrawerModule,
    NzEmptyModule,
    NzFormModule,
    NzInputModule,
    NzModalModule,
    NzPopconfirmModule,
    NzProgressModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
  ],
  template: `
    <!-- Thanh chuyển phân mục rõ ràng với huy hiệu đếm việc chờ -->
    <nav class="phan-muc-bm" aria-label="Phân mục Trưởng Bộ môn">
      <button
        type="button"
        class="nut-phan-muc"
        [class.dang-chon]="phanDangXem() === 'duyet'"
        (click)="chonPhan('duyet')"
      >
        <span>1. Duyệt đề tài</span>
        @if (choDuyet().length > 0) {
          <span class="upm-tab-badge">{{ choDuyet().length }}</span>
        } @else {
          <span class="upm-tab-badge upm-tab-badge--calm">0</span>
        }
      </button>

      <button
        type="button"
        class="nut-phan-muc"
        [class.dang-chon]="phanDangXem() === 'phan-cong'"
        (click)="chonPhan('phan-cong')"
      >
        <span>2. Phân công GVHD / GVĐD</span>
        @if (soChuaCoGvhd() > 0) {
          <span class="upm-tab-badge">{{ soChuaCoGvhd() }}</span>
        } @else {
          <span class="upm-tab-badge upm-tab-badge--calm">{{ hoSo().length }}</span>
        }
      </button>

      <button
        type="button"
        class="nut-phan-muc"
        [class.dang-chon]="phanDangXem() === 'don'"
        (click)="chonPhan('don')"
      >
        <span>3. Đơn đổi GVHD / đề tài</span>
        @if (soDonChoXuLy() > 0) {
          <span class="upm-tab-badge">{{ soDonChoXuLy() }}</span>
        } @else {
          <span class="upm-tab-badge upm-tab-badge--calm">{{ don().length }}</span>
        }
      </button>

      <button
        type="button"
        class="nut-phan-muc"
        [class.dang-chon]="phanDangXem() === 'tai'"
        (click)="chonPhan('tai')"
      >
        <span>4. Tải giảng viên ({{ tai().length }})</span>
      </button>
    </nav>

    <!-- ===================== 1. DUYỆT ĐỀ TÀI ===================== -->
    @if (phanDangXem() === 'duyet') {
      <div class="thanh">
        <div class="bo-loc-pc">
          <button
            nz-button
            nzSize="small"
            [nzType]="locDeTaiBm() === 'CHO_DUYET' ? 'primary' : 'default'"
            (click)="locDeTaiBm.set('CHO_DUYET')"
          >
            Chờ duyệt ({{ choDuyet().length }})
          </button>
          <button
            nz-button
            nzSize="small"
            [nzType]="locDeTaiBm() === 'TAT_CA' ? 'primary' : 'default'"
            (click)="locDeTaiBm.set('TAT_CA')"
          >
            Tất cả đề tài bộ môn ({{ deTais().length }})
          </button>
          <input
            class="o-tim"
            nz-input
            nzSize="small"
            placeholder="Tìm tên đề tài, GV/SV đề xuất..."
            [ngModel]="tuKhoaDeTai()"
            (ngModelChange)="tuKhoaDeTai.set($event)"
            aria-label="Tìm đề tài bộ môn"
          />
        </div>

        @if (choDuyetKhongTrung().length > 1) {
          <button
            nz-button
            class="upm-btn-confirm"
            [nzLoading]="dangDuyetHangLoat()"
            nz-popconfirm
            [nzPopconfirmTitle]="
              'Duyệt tất cả ' +
              choDuyetKhongTrung().length +
              ' đề tài hợp lệ (không cảnh báo trùng)?'
            "
            (nzOnConfirm)="duyetTatCaHopLe()"
          >
            Duyệt tất cả đề tài hợp lệ ({{ choDuyetKhongTrung().length }})
          </button>
        }
      </div>

      <nz-table
        #duyetBang
        nzSize="middle"
        [nzData]="deTaiBmLoc()"
        [nzPageSize]="15"
        [nzHideOnSinglePage]="true"
        [nzLoading]="dangTai()"
      >
        <thead>
          <tr>
            <th>Đề tài</th>
            <th>Bộ môn</th>
            <th>Đề xuất bởi</th>
            <th>Loại</th>
            <th nzAlign="right">SV tối đa</th>
            <th>Trạng thái</th>
            <th>Thao tác duyệt</th>
          </tr>
        </thead>
        <tbody>
          @for (d of duyetBang.data; track d.id) {
            <tr>
              <td>
                <div class="ten-dam">{{ d.tenDeTai }}</div>
                @if (d.moTa) {
                  <div class="phu">{{ d.moTa }}</div>
                }
                @if (d.canhBaoTrung) {
                  <nz-tag nzColor="gold">Trùng năm trước</nz-tag>
                }
              </td>
              <td>{{ d.maBoMon }}</td>
              <td>
                @if (d.nguonDeXuat === 'SV') {
                  <nz-tag nzColor="purple">
                    SV: {{ d.maSVDeXuat }}{{ d.hoTenSVDeXuat ? ' – ' + d.hoTenSVDeXuat : '' }}
                  </nz-tag>
                  @if (d.tenGVDeXuat) {
                    <div class="phu">GV nhận: {{ d.tenGVDeXuat }}</div>
                  }
                } @else {
                  <span>{{ d.tenGVDeXuat ?? '—' }}</span>
                }
              </td>
              <td>{{ loai(d.loaiDeTai) }}</td>
              <td class="so">{{ d.maxSV }}</td>
              <td>
                <nz-tag [nzColor]="trangThaiDt(d.trangThaiDuyet).color">
                  {{ trangThaiDt(d.trangThaiDuyet).label }}
                </nz-tag>
              </td>
              <td class="hanh-dong">
                @if (d.trangThaiDuyet === 'ChoDuyet') {
                  <button nz-button nzSize="small" class="upm-btn-confirm" (click)="duyet(d, true)">
                    Duyệt
                  </button>
                  <button nz-button nzSize="small" nzDanger (click)="duyet(d, false)">
                    Từ chối
                  </button>
                } @else {
                  <span class="phu">—</span>
                }
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="7">
                <nz-empty nzNotFoundContent="Không có đề tài nào chờ Bộ môn duyệt." />
              </td>
            </tr>
          }
        </tbody>
      </nz-table>
    }

    <!-- ===================== 2. PHÂN CÔNG GVHD / GVĐD ===================== -->
    @if (phanDangXem() === 'phan-cong') {
      <!-- Dải tóm tắt tải GV gọn gàng ngay phía trên bảng phân công -->
      @if (tai().length > 0) {
        <div class="dai-tai-gon" aria-label="Tóm tắt tải giảng viên">
          <span class="dai-tai-nhan">Tải GV hiện tại:</span>
          @for (g of tai(); track g.giangVienId) {
            <span class="chip-gv" [class.vuot]="g.mucTai === 'VuotQuota'">
              <strong>{{ g.maGV }}</strong> {{ g.hoTen }}:
              <span class="tabular-nums">{{ g.dangCo }}/{{ g.quota }}</span>
            </span>
          }
        </div>
      }

      <!-- Thanh xác nhận hàng loạt khi có lựa chọn nháp -->
      @if (soHoSoCoNhap() > 0) {
        <div class="thanh-xac-nhan-nhap" role="status">
          <div>
            <strong>Đang có {{ soHoSoCoNhap() }} sinh viên đã chọn GVHD nháp (chưa lưu).</strong>
            <span class="phu">
              Bấm «Xác nhận lưu tất cả» để ghi phân công hàng loạt hoặc bấm «Xác nhận» từng dòng.
            </span>
          </div>
          <div class="cum-nut-nhap">
            <button nz-button nzSize="small" (click)="xoaTatCaNhap()">Xóa chọn nháp</button>
            <button
              nz-button
              nzSize="small"
              class="upm-btn-confirm"
              [nzLoading]="dangLuuHangLoat()"
              (click)="xacNhanTatCaNhap()"
            >
              Xác nhận lưu tất cả ({{ soHoSoCoNhap() }} hồ sơ)
            </button>
          </div>
        </div>
      }

      <div class="thanh">
        <div class="bo-loc-pc">
          <button
            nz-button
            nzSize="small"
            [nzType]="boLocPhanCong() === 'TAT_CA' ? 'primary' : 'default'"
            (click)="boLocPhanCong.set('TAT_CA')"
          >
            Tất cả ({{ hoSo().length }})
          </button>
          <button
            nz-button
            nzSize="small"
            [nzType]="boLocPhanCong() === 'CHUA_GVHD' ? 'primary' : 'default'"
            (click)="boLocPhanCong.set('CHUA_GVHD')"
          >
            Chưa có GVHD ({{ soChuaCoGvhd() }})
          </button>
          <button
            nz-button
            nzSize="small"
            [nzType]="boLocPhanCong() === 'CHUA_GVDD' ? 'primary' : 'default'"
            (click)="boLocPhanCong.set('CHUA_GVDD')"
          >
            Chưa có GVĐD ({{ soChuaCoGvdd() }})
          </button>
          <input
            class="o-tim"
            nz-input
            nzSize="small"
            placeholder="Tìm mã SV, họ tên, đề tài..."
            [ngModel]="tuKhoaPhanCong()"
            (ngModelChange)="tuKhoaPhanCong.set($event)"
            aria-label="Tìm sinh viên phân công"
          />
        </div>
        <div class="cum-goi-y">
          <button
            nz-button
            nzType="primary"
            nzGhost
            (click)="goiY()"
            [nzLoading]="dangGoiY()"
            [disabled]="soChuaCoGvhd() === 0"
          >
            Gợi ý tự động theo tải GV
          </button>
        </div>
      </div>

      <nz-table
        #phanCongBang
        nzSize="small"
        [nzData]="hoSoLoc()"
        [nzPageSize]="20"
        [nzHideOnSinglePage]="true"
        [nzLoading]="dangTai()"
      >
        <thead>
          <tr>
            <th>Mã SV</th>
            <th class="cot-ten-sv">Họ tên</th>
            <th class="cot-de-tai-pc">Đề tài</th>
            <th>GVHD</th>
            <th>GVĐD</th>
            <th>Đồng HD</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          @for (h of phanCongBang.data; track h.svTrongDotId) {
            <tr>
              <td class="cot-ma-sv">
                <code>{{ h.maSV }}</code>
              </td>
              <td class="cot-ten-sv">{{ h.hoTen }}</td>
              <td class="cot-de-tai-pc">
                @if (h.tenDeTai) {
                  {{ h.tenDeTai }}
                } @else {
                  <span class="chua-co-dt">Chưa gán đề tài</span>
                }
              </td>
              <td>
                @if (h.gvhd) {
                  <span>{{ h.gvhd.maGV }} – {{ h.gvhd.hoTen }}</span>
                } @else {
                  <nz-select
                    class="o-chon"
                    nzShowSearch
                    [nzDropdownMatchSelectWidth]="false"
                    nzPlaceHolder="Chọn GVHD"
                    [ngModel]="luaChon(h.svTrongDotId).gvhd"
                    (ngModelChange)="capNhat(h.svTrongDotId, 'gvhd', $event)"
                  >
                    @for (g of tai(); track g.giangVienId) {
                      <nz-option
                        [nzValue]="g.giangVienId"
                        [nzLabel]="g.maGV + ' – ' + g.hoTen + ' (' + g.dangCo + '/' + g.quota + ')'"
                      />
                    }
                  </nz-select>
                }
              </td>
              <td>
                @if (h.gvdd) {
                  <span>{{ h.gvdd.maGV }} – {{ h.gvdd.hoTen }}</span>
                } @else if (h.gvhd) {
                  —
                } @else {
                  <nz-select
                    class="o-chon"
                    nzAllowClear
                    nzShowSearch
                    [nzDropdownMatchSelectWidth]="false"
                    nzPlaceHolder="Chọn GVĐD"
                    [ngModel]="luaChon(h.svTrongDotId).gvdd"
                    (ngModelChange)="capNhat(h.svTrongDotId, 'gvdd', $event)"
                  >
                    @for (g of tai(); track g.giangVienId) {
                      <nz-option
                        [nzValue]="g.giangVienId"
                        [nzLabel]="g.maGV + ' – ' + g.hoTen + ' (' + g.dangCo + '/' + g.quota + ')'"
                      />
                    }
                  </nz-select>
                }
              </td>
              <td>
                @if (h.dongHD.length > 0) {
                  {{ tenDanhSach(h.dongHD) }}
                } @else if (!h.gvhd) {
                  <nz-select
                    class="o-chon"
                    nzMode="multiple"
                    nzShowSearch
                    [nzDropdownMatchSelectWidth]="false"
                    nzPlaceHolder="Đồng HD (tùy chọn)"
                    [ngModel]="luaChon(h.svTrongDotId).dongHd"
                    (ngModelChange)="capNhat(h.svTrongDotId, 'dongHd', $event)"
                  >
                    @for (g of tai(); track g.giangVienId) {
                      <nz-option
                        [nzValue]="g.giangVienId"
                        [nzLabel]="g.maGV + ' – ' + g.hoTen + ' (' + g.dangCo + '/' + g.quota + ')'"
                      />
                    }
                  </nz-select>
                }
              </td>
              <td class="hanh-dong">
                @if (!h.gvhd) {
                  <!-- eslint-disable-next-line @angular-eslint/template/label-has-associated-control -- NG-ZORRO dựng <input> bên trong label -->
                  <label
                    nz-checkbox
                    [ngModel]="luaChon(h.svTrongDotId).vuotQuota"
                    (ngModelChange)="capNhat(h.svTrongDotId, 'vuotQuota', $event)"
                  >
                    Vượt quota
                  </label>
                  <button
                    nz-button
                    nzType="primary"
                    nzSize="small"
                    [disabled]="!luaChon(h.svTrongDotId).gvhd"
                    (click)="xacNhan(h)"
                  >
                    Xác nhận
                  </button>
                }
                <button nz-button nzSize="small" (click)="moLichSu(h)">Lịch sử</button>
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="7">
                <nz-empty nzNotFoundContent="Không có sinh viên trong phạm vi." />
              </td>
            </tr>
          }
        </tbody>
      </nz-table>
    }

    <!-- ===================== 3. ĐƠN ĐỔI GVHD / ĐỀ TÀI ===================== -->
    @if (phanDangXem() === 'don') {
      <nz-table
        #donBang
        nzSize="middle"
        [nzData]="don()"
        [nzShowPagination]="false"
        [nzLoading]="dangTai()"
      >
        <thead>
          <tr>
            <th>Sinh viên</th>
            <th>Loại đơn</th>
            <th>Nội dung đề nghị</th>
            <th>Hiện tại</th>
            <th>Trạng thái</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          @for (d of donBang.data; track d.donTuId) {
            <tr>
              <td>
                <strong>{{ d.maSV }}</strong> – {{ d.hoTen }}
              </td>
              <td>{{ nhanDon(d.loaiDon) }}</td>
              <td class="noi-dung">{{ d.noiDung }}</td>
              <td>{{ d.gvhdHienTai ? 'GVHD: ' + d.gvhdHienTai : (d.tenDeTai ?? '') }}</td>
              <td>
                @if (d.trangThai === 'ChoXuLy') {
                  <nz-tag nzColor="orange">Chờ duyệt</nz-tag>
                } @else if (d.trangThai === 'DaDuyet') {
                  <nz-tag nzColor="green">Đã duyệt</nz-tag>
                } @else {
                  <nz-tag nzColor="red">Từ chối</nz-tag>
                }
              </td>
              <td class="hanh-dong">
                @if (d.trangThai === 'ChoXuLy') {
                  <button nz-button nzType="primary" nzSize="small" (click)="moDuyetDon(d)">
                    Xử lý đơn
                  </button>
                } @else {
                  <span class="phu">{{ d.ketQuaXuLy }}</span>
                }
              </td>
            </tr>
          } @empty {
            <tr>
              <td colspan="6"><nz-empty nzNotFoundContent="Không có đơn đổi GVHD / đề tài." /></td>
            </tr>
          }
        </tbody>
      </nz-table>
    }

    <!-- ===================== 4. CHI TIẾT TẢI GIẢNG VIÊN ===================== -->
    @if (phanDangXem() === 'tai') {
      <div class="the-gv">
        @for (g of tai(); track g.giangVienId) {
          <div class="the" [class.vuot]="g.mucTai === 'VuotQuota'">
            <div class="ten">{{ g.maGV }} – {{ g.hoTen }}</div>
            <div class="phu">
              {{
                g.loaiGV === 'NgoaiTruong'
                  ? 'Ngoài trường'
                  : g.loaiGV === 'CoHuu'
                    ? 'Cơ hữu'
                    : 'Thỉnh giảng'
              }}
            </div>
            <div class="so-luong">
              <strong>{{ g.dangCo }}/{{ g.quota }}</strong> SV
              <nz-tag [nzColor]="mucTai(g.mucTai).color">{{ mucTai(g.mucTai).label }}</nz-tag>
            </div>
            <nz-progress
              [nzPercent]="tyLe(g.dangCo, g.quota)"
              [nzShowInfo]="false"
              [nzStatus]="g.mucTai === 'VuotQuota' ? 'exception' : 'normal'"
            />
          </div>
        } @empty {
          <nz-empty nzNotFoundContent="Chưa có giảng viên trong phạm vi bộ môn." />
        }
      </div>
    }

    <nz-modal
      [nzVisible]="donDangXu() !== null"
      nzTitle="Xử lý đơn điều chỉnh"
      [nzOkText]="xuLyDongY() ? 'Duyệt và ghi quyết định' : 'Từ chối'"
      [nzOkDanger]="!xuLyDongY()"
      [nzOkDisabled]="!hopLeXuLy()"
      [nzOkLoading]="dangXuLy()"
      (nzOnCancel)="donDangXu.set(null)"
      (nzOnOk)="xuLyDon()"
    >
      <ng-container *nzModalContent>
        @if (donDangXu(); as d) {
          <p>
            <strong>{{ d.maSV }} – {{ d.hoTen }}</strong> · {{ nhanDon(d.loaiDon) }}
          </p>
          <blockquote>{{ d.noiDung }}</blockquote>
          <div class="chon-quyet-dinh">
            <nz-select
              [ngModel]="xuLyDongY()"
              (ngModelChange)="xuLyDongY.set($event)"
              aria-label="Quyết định"
            >
              <nz-option [nzValue]="true" nzLabel="Chấp nhận" />
              <nz-option [nzValue]="false" nzLabel="Từ chối" />
            </nz-select>
          </div>
          @if (xuLyDongY()) {
            <form nz-form nzLayout="vertical" [formGroup]="formXuLy">
              <nz-form-item>
                <nz-form-label>Số quyết định điều chỉnh</nz-form-label>
                <nz-form-control
                  ><input
                    nz-input
                    formControlName="soQuyetDinh"
                    maxlength="50"
                    placeholder="Tự động tăng nếu để trống (VD: QD001)"
                /></nz-form-control>
              </nz-form-item>
              <nz-form-item>
                <nz-form-label nzRequired>Ngày ký</nz-form-label>
                <nz-form-control
                  ><input nz-input type="date" formControlName="ngayKy"
                /></nz-form-control>
              </nz-form-item>
              @if (d.loaiDon === 'DoiGVHD') {
                <nz-form-item>
                  <nz-form-label nzRequired>GVHD mới</nz-form-label>
                  <nz-form-control>
                    <nz-select
                      formControlName="giangVienMoiId"
                      nzShowSearch
                      [nzDropdownMatchSelectWidth]="false"
                      nzPlaceHolder="Chọn GVHD mới"
                    >
                      @for (g of tai(); track g.giangVienId) {
                        <nz-option
                          [nzValue]="g.giangVienId"
                          [nzLabel]="
                            g.maGV + ' – ' + g.hoTen + ' (' + g.dangCo + '/' + g.quota + ')'
                          "
                        />
                      }
                    </nz-select>
                  </nz-form-control>
                </nz-form-item>
              } @else {
                <nz-form-item>
                  <nz-form-label nzRequired>Tên đề tài mới</nz-form-label>
                  <nz-form-control
                    ><input nz-input formControlName="tenDeTaiMoi" maxlength="500"
                  /></nz-form-control>
                </nz-form-item>
              }
            </form>
          } @else {
            <textarea
              nz-input
              rows="3"
              placeholder="Nhập lý do từ chối đơn (bắt buộc)..."
              [ngModel]="lyDoTuChoi()"
              (ngModelChange)="lyDoTuChoi.set($event)"
              aria-label="Lý do từ chối"
            ></textarea>
          }
        }
      </ng-container>
    </nz-modal>

    <nz-drawer
      [nzVisible]="lichSu() !== null"
      [nzWidth]="560"
      nzTitle="Lịch sử phân công"
      (nzOnClose)="lichSu.set(null)"
    >
      <ng-container *nzDrawerContent>
        <nz-table nzSize="small" [nzData]="lichSuDs()" [nzShowPagination]="false">
          <thead>
            <tr>
              <th>Vai trò</th>
              <th>Giảng viên</th>
              <th>Từ</th>
              <th>Đến</th>
              <th>Ghi chú</th>
            </tr>
          </thead>
          <tbody>
            @for (x of lichSuDs(); track x.id) {
              <tr>
                <td>{{ vaiTro(x.vaiTro) }}</td>
                <td>{{ x.maGV }} – {{ x.hoTen }}</td>
                <td>{{ x.ngayBatDau | date: 'dd/MM/yyyy' }}</td>
                <td>{{ x.ngayKetThuc ? (x.ngayKetThuc | date: 'dd/MM/yyyy') : 'Hiện hành' }}</td>
                <td>
                  {{ x.lyDoThayDoi ?? '' }} {{ x.soQuyetDinh ? '(QĐ ' + x.soQuyetDinh + ')' : ''
                  }}{{ x.vuotQuotaDuyetBoi ? ' · duyệt vượt quota' : '' }}
                </td>
              </tr>
            }
          </tbody>
        </nz-table>
      </ng-container>
    </nz-drawer>
  `,
  styles: `
    .phan-muc-bm {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      padding: 6px;
      border-radius: 10px;
      background: var(--utc2-gold-cream, #fcf9e3);
      border: 1px solid #dfd390;
      margin-bottom: 16px;
    }
    .nut-phan-muc {
      display: inline-flex;
      align-items: center;
      gap: 8px;
      padding: 8px 14px;
      border: 1.5px solid transparent;
      border-radius: 7px;
      background: transparent;
      color: #1e293b;
      font-size: 13.5px;
      font-weight: 600;
      cursor: pointer;
    }
    .nut-phan-muc:hover {
      background: #ffffff;
      border-color: #d8d1ae;
      color: #111827;
    }
    .nut-phan-muc.dang-chon {
      background: var(--utc2-gold, #f5d033);
      border-color: #1e293b;
      color: #111827;
      font-weight: 700;
      box-shadow: 0 1px 2px rgb(17 24 39 / 10%);
    }

    .dai-tai-gon {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 6px;
      padding: 8px 12px;
      border-radius: 8px;
      background: #f8fafc;
      border: 1px solid var(--upm-border);
      margin-bottom: 12px;
      font-size: 12.5px;
    }
    .dai-tai-nhan {
      font-weight: 650;
      color: var(--upm-muted);
      margin-right: 4px;
    }
    .chip-gv {
      padding: 2px 8px;
      border-radius: 6px;
      background: #ffffff;
      border: 1px solid #cbd5e1;
      color: var(--upm-ink);
    }
    .chip-gv.vuot {
      border-color: #fca5a5;
      background: #fef2f2;
      color: #b91c1c;
    }

    .thanh-xac-nhan-nhap {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      padding: 12px 14px;
      border-radius: 9px;
      background: #f0fdf4;
      border: 1px solid #86efac;
      margin-bottom: 12px;
    }
    .cum-nut-nhap {
      display: flex;
      gap: 8px;
      align-items: center;
    }

    .ten-dam {
      font-weight: 600;
    }
    .so {
      text-align: right;
    }
    .thanh {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      gap: 12px;
      align-items: center;
      margin-bottom: 12px;
    }
    .bo-loc-pc {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      align-items: center;
    }
    .o-tim {
      width: 240px;
    }
    .cum-goi-y {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      align-items: center;
    }
    .the-gv {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(220px, 1fr));
      gap: 12px;
    }
    .the {
      border: 1px solid var(--upm-border);
      background: #fff;
      border-radius: 10px;
      padding: 12px 14px;
    }
    .the.vuot {
      border-color: #fca5a5;
      background: #fef2f2;
    }
    .ten {
      font-weight: 600;
    }
    .phu {
      color: var(--upm-muted);
      font-size: 12.5px;
    }
    .so-luong {
      margin: 6px 0;
    }
    .o-chon {
      min-width: 195px;
      width: 100%;
    }
    .cot-ma-sv {
      white-space: nowrap;
    }
    .cot-ten-sv {
      min-width: 155px;
      white-space: nowrap;
      font-weight: 500;
    }
    .cot-de-tai-pc {
      min-width: 150px;
      max-width: 280px;
    }
    .chua-co-dt {
      display: inline-block;
      white-space: nowrap;
      font-size: 12px;
      color: var(--color-muted-foreground);
      padding: 1px 7px;
      border-radius: 5px;
      background: var(--color-muted);
    }
    .hanh-dong {
      white-space: nowrap;
    }
    .hanh-dong a,
    .hanh-dong button {
      margin-right: 6px;
    }
    .noi-dung {
      max-width: 340px;
      white-space: pre-line;
    }
    .chon-quyet-dinh {
      margin: 8px 0 12px;
    }
  `,
})
export class TabBmComponent {
  readonly dotId = input.required<number>();
  readonly phanMacDinh = input<PhanMucBm | null>(null);

  private readonly api = inject(DeTaiService);
  private readonly viecCho = inject(ViecChoXuLyService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly loai = nhanLoaiDeTai;
  protected readonly trangThaiDt = nhanTrangThaiDeTai;
  protected readonly mucTai = nhanMucTai;
  protected readonly nhanDon = nhanLoaiDon;
  protected readonly vaiTro = nhanVaiTro;
  protected readonly tyLe = tyLeTai;
  protected readonly loaiLuaChon = LOAI_DE_TAI_LUA_CHON;

  protected readonly phanDangXem = signal<PhanMucBm>('duyet');
  private daChonPhanThuCong = false;

  protected readonly dangTai = signal(false);
  protected readonly deTais = signal<DeTaiItem[]>([]);
  protected readonly locDeTaiBm = signal<'CHO_DUYET' | 'TAT_CA'>('CHO_DUYET');
  protected readonly tuKhoaDeTai = signal('');
  protected readonly dangDuyetHangLoat = signal(false);

  protected readonly choDuyet = computed(() =>
    this.deTais().filter((d) => d.trangThaiDuyet === 'ChoDuyet'),
  );
  protected readonly choDuyetKhongTrung = computed(() =>
    this.choDuyet().filter((d) => !d.canhBaoTrung),
  );
  protected readonly deTaiBmLoc = computed(() => {
    const nguon = this.locDeTaiBm() === 'CHO_DUYET' ? this.choDuyet() : this.deTais();
    const q = this.tuKhoaDeTai().trim().toLowerCase();
    if (!q) return nguon;
    return nguon.filter(
      (d) =>
        d.tenDeTai.toLowerCase().includes(q) ||
        (d.tenGVDeXuat ?? '').toLowerCase().includes(q) ||
        (d.maSVDeXuat ?? '').toLowerCase().includes(q) ||
        (d.hoTenSVDeXuat ?? '').toLowerCase().includes(q),
    );
  });

  protected readonly tai = signal<TaiGiangVienItem[]>([]);
  protected readonly hoSo = signal<PhanCongHoSoItem[]>([]);
  protected readonly boLocPhanCong = signal<'TAT_CA' | 'CHUA_GVHD' | 'CHUA_GVDD'>('CHUA_GVHD');
  protected readonly tuKhoaPhanCong = signal('');
  protected readonly soChuaCoGvhd = computed(() => this.hoSo().filter((h) => !h.gvhd).length);
  protected readonly soChuaCoGvdd = computed(() => this.hoSo().filter((h) => !h.gvdd).length);
  protected readonly hoSoLoc = computed(() => {
    const loc = this.boLocPhanCong();
    const q = this.tuKhoaPhanCong().trim().toLowerCase();
    return this.hoSo().filter((h) => {
      if (loc === 'CHUA_GVHD' && h.gvhd) return false;
      if (loc === 'CHUA_GVDD' && h.gvdd) return false;
      if (!q) return true;
      return (
        h.maSV.toLowerCase().includes(q) ||
        h.hoTen.toLowerCase().includes(q) ||
        (h.tenDeTai ?? '').toLowerCase().includes(q)
      );
    });
  });

  protected readonly don = signal<DonDieuChinhItem[]>([]);
  protected readonly soDonChoXuLy = computed(
    () => this.don().filter((d) => d.trangThai === 'ChoXuLy').length,
  );

  protected readonly luaChonMap = signal<Record<number, LuaChonPhanCong>>({});
  protected readonly dangGoiY = signal(false);
  protected readonly dangLuuHangLoat = signal(false);
  protected readonly lichSu = signal<PhanCongHoSoItem | null>(null);
  protected readonly lichSuDs = signal<PhanCongLichSuItem[]>([]);

  /** Các hồ sơ chưa có GVHD nhưng đã được chọn GVHD nháp (từ gợi ý hoặc chọn tay). */
  protected readonly hoSoCoNhap = computed(() => {
    const map = this.luaChonMap();
    return this.hoSo().filter((h) => !h.gvhd && map[h.svTrongDotId]?.gvhd != null);
  });
  protected readonly soHoSoCoNhap = computed(() => this.hoSoCoNhap().length);

  // ----- xử lý đơn
  protected readonly donDangXu = signal<DonDieuChinhItem | null>(null);
  protected readonly xuLyDongY = signal(true);
  protected readonly lyDoTuChoi = signal('');
  protected readonly dangXuLy = signal(false);
  protected readonly formXuLy = this.fb.group({
    soQuyetDinh: ['', [Validators.maxLength(50)]],
    ngayKy: ['', Validators.required],
    giangVienMoiId: new FormControl<number | null>(null),
    tenDeTaiMoi: ['', Validators.maxLength(500)],
  });

  protected hopLeXuLy(): boolean {
    const d = this.donDangXu();
    if (!d) return false;
    if (!this.xuLyDongY()) return this.lyDoTuChoi().trim().length > 0;
    const v = this.formXuLy.getRawValue();
    if (!v.ngayKy) return false;
    return d.loaiDon === 'DoiGVHD' ? v.giangVienMoiId != null : v.tenDeTaiMoi.trim().length > 0;
  }

  constructor() {
    effect(() => {
      const phan = this.phanMacDinh();
      if (phan) {
        untracked(() => {
          this.daChonPhanThuCong = true;
          this.phanDangXem.set(phan);
        });
      }
    });

    effect(() => {
      this.dotId();
      untracked(() => {
        this.nap();
      });
    });
  }

  protected chonPhan(phan: PhanMucBm): void {
    this.daChonPhanThuCong = true;
    this.phanDangXem.set(phan);
  }

  protected duyet(d: DeTaiItem, dongY: boolean): void {
    this.api
      .deTaiBoMonDuyet({ id: d.id, body: { dongY } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.message.success(dongY ? 'Đã duyệt đề tài.' : 'Đã từ chối đề tài.');
        this.nap();
        this.viecCho.lamMoi();
      });
  }

  protected duyetTatCaHopLe(): void {
    const ds = this.choDuyetKhongTrung();
    if (ds.length === 0) return;
    this.dangDuyetHangLoat.set(true);
    forkJoin(
      ds.map((d) =>
        this.api
          .deTaiBoMonDuyet({ id: d.id, body: { dongY: true } })
          .pipe(catchError(() => of(null))),
      ),
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((kq) => {
        this.dangDuyetHangLoat.set(false);
        const thanhCong = kq.filter((x) => x !== null).length;
        this.message.success(`Đã duyệt hàng loạt ${thanhCong}/${ds.length} đề tài.`);
        this.nap();
        this.viecCho.lamMoi();
      });
  }

  protected luaChon(id: number): LuaChonPhanCong {
    return this.luaChonMap()[id] ?? MAC_DINH_LUA_CHON;
  }

  protected capNhat(id: number, khoa: keyof LuaChonPhanCong, gia: unknown): void {
    const cu = this.luaChon(id);
    this.luaChonMap.set({ ...this.luaChonMap(), [id]: { ...cu, [khoa]: gia as never } });
  }

  protected xoaTatCaNhap(): void {
    this.luaChonMap.set({});
  }

  /** Gợi ý chỉ điền vào lựa chọn nháp; có thanh xác nhận lưu hàng loạt ngay phía trên (B05). */
  protected goiY(): void {
    this.dangGoiY.set(true);
    this.api
      .deTaiGoiYPhanCong({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (gy: GoiYPhanCongItem[]) => {
          const map = { ...this.luaChonMap() };
          for (const g of gy) {
            if (g.goiYGVHDId == null) continue;
            map[g.svTrongDotId] = { gvhd: g.goiYGVHDId, gvdd: null, dongHd: [], vuotQuota: false };
          }
          this.luaChonMap.set(map);
          this.dangGoiY.set(false);
          const so = gy.filter((g) => g.goiYGVHDId != null).length;
          this.message.info(
            `Đã điền gợi ý GVHD cho ${so} sinh viên. Bấm «Xác nhận lưu tất cả» để lưu ngay.`,
          );
        },
        error: () => this.dangGoiY.set(false),
      });
  }

  protected xacNhan(h: PhanCongHoSoItem): void {
    const l = this.luaChon(h.svTrongDotId);
    if (l.gvhd == null) return;
    this.api
      .deTaiPhanCong({
        body: {
          svTrongDotId: h.svTrongDotId,
          gvhdId: l.gvhd,
          gvddId: l.gvdd,
          dongHDIds: l.dongHd,
          deTaiId: h.deTaiId ?? null,
          vuotQuotaXacNhan: l.vuotQuota,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(() => {
        this.message.success(`Đã phân công cho ${h.maSV}.`);
        const map = { ...this.luaChonMap() };
        delete map[h.svTrongDotId];
        this.luaChonMap.set(map);
        this.nap();
        this.viecCho.lamMoi();
      });
  }

  protected xacNhanTatCaNhap(): void {
    const ds = this.hoSoCoNhap();
    if (ds.length === 0) return;
    this.dangLuuHangLoat.set(true);
    forkJoin(
      ds.map((h) => {
        const l = this.luaChon(h.svTrongDotId);
        return this.api
          .deTaiPhanCong({
            body: {
              svTrongDotId: h.svTrongDotId,
              gvhdId: l.gvhd!,
              gvddId: l.gvdd,
              dongHDIds: l.dongHd,
              deTaiId: h.deTaiId ?? null,
              vuotQuotaXacNhan: l.vuotQuota,
            },
          })
          .pipe(catchError(() => of(null)));
      }),
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((kq) => {
        this.dangLuuHangLoat.set(false);
        const thanhCong = kq.filter((x) => x !== null).length;
        this.luaChonMap.set({});
        this.message.success(`Đã xác nhận lưu phân công cho ${thanhCong}/${ds.length} hồ sơ.`);
        this.nap();
        this.viecCho.lamMoi();
      });
  }

  protected tenDanhSach(ds: { maGV: string; hoTen?: string }[]): string {
    return ds.map((x) => (x.hoTen ? `${x.maGV} – ${x.hoTen}` : x.maGV)).join(', ');
  }

  protected moLichSu(h: PhanCongHoSoItem): void {
    this.lichSu.set(h);
    this.api
      .svLichSuPhanCong({ id: h.svTrongDotId })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => this.lichSuDs.set(ds));
  }

  protected moDuyetDon(d: DonDieuChinhItem): void {
    this.xuLyDongY.set(true);
    this.lyDoTuChoi.set('');
    this.formXuLy.reset({
      soQuyetDinh: '',
      ngayKy: new Date().toISOString().slice(0, 10),
      giangVienMoiId: null,
      tenDeTaiMoi: '',
    });
    this.donDangXu.set(d);
  }

  protected xuLyDon(): void {
    const d = this.donDangXu();
    if (!d || !this.hopLeXuLy()) {
      this.message.warning('Cần điền đủ thông tin quyết định (hoặc lý do từ chối).');
      return;
    }
    const v = this.formXuLy.getRawValue();
    this.dangXuLy.set(true);
    this.api
      .deTaiDuyetDonDieuChinh({
        id: d.donTuId,
        body: this.xuLyDongY()
          ? {
              dongY: true,
              soQuyetDinh: v.soQuyetDinh.trim(),
              ngayKy: v.ngayKy,
              giangVienMoiId: d.loaiDon === 'DoiGVHD' ? v.giangVienMoiId : null,
              tenDeTaiMoi: d.loaiDon === 'DoiDeTai' ? v.tenDeTaiMoi.trim() : null,
              moTaMoi: null,
              lyDo: null,
            }
          : {
              dongY: false,
              lyDo: this.lyDoTuChoi().trim(),
              soQuyetDinh: null,
              ngayKy: null,
              giangVienMoiId: null,
              tenDeTaiMoi: null,
              moTaMoi: null,
            },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangXuLy.set(false);
          this.donDangXu.set(null);
          this.message.success('Đã xử lý đơn.');
          this.nap();
          this.viecCho.lamMoi();
        },
        error: () => this.dangXuLy.set(false),
      });
  }

  private nap(): void {
    this.dangTai.set(true);
    forkJoin({
      deTai: this.api.deTaiDanhSach({ dotId: this.dotId() }).pipe(catchError(() => of([]))),
      phanCong: this.api
        .deTaiPhanCongDot({ dotId: this.dotId() })
        .pipe(catchError(() => of({ hoSo: [], tai: [] }))),
      don: this.api
        .deTaiDonDieuChinhDanhSach({ dotId: this.dotId() })
        .pipe(catchError(() => of([]))),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(({ deTai, phanCong, don }) => {
        this.deTais.set(deTai);
        this.hoSo.set(phanCong.hoSo);
        this.tai.set(phanCong.tai);
        this.don.set(don);
        this.dangTai.set(false);

        if (phanCong.hoSo.every((h) => !!h.gvhd)) {
          this.boLocPhanCong.set('TAT_CA');
        }

        // Tự động mở phân mục đang có việc chờ xử lý nếu người dùng chưa chọn tay.
        if (!this.daChonPhanThuCong && !this.phanMacDinh()) {
          const coDeTaiCho = deTai.some((d) => d.trangThaiDuyet === 'ChoDuyet');
          const coChuaGvhd = phanCong.hoSo.some((h) => !h.gvhd);
          const coDonCho = don.some((x) => x.trangThai === 'ChoXuLy');
          if (!coDeTaiCho && coChuaGvhd) {
            this.phanDangXem.set('phan-cong');
          } else if (!coDeTaiCho && !coChuaGvhd && coDonCho) {
            this.phanDangXem.set('don');
          }
        }
      });
  }
}
