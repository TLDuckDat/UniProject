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
  FormsModule,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzDrawerModule } from 'ng-zorro-antd/drawer';
import { NzEmptyModule } from 'ng-zorro-antd/empty';
import { NzFormModule } from 'ng-zorro-antd/form';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzMessageService } from 'ng-zorro-antd/message';
import { NzModalModule } from 'ng-zorro-antd/modal';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { NzTooltipModule } from 'ng-zorro-antd/tooltip';

import type { DeTaiItem } from '../../api/models/de-tai-item';
import type { GiangVienTomTat } from '../../api/models/giang-vien-tom-tat';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { NguyenVongItem } from '../../api/models/nguyen-vong-item';
import { DeTaiService } from '../../api/services/de-tai.service';
import { HoSoCuaToiService } from '../../api/services/ho-so-cua-toi.service';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import { TrangThaiTagComponent } from '../../shared/components/trang-thai-tag/trang-thai-tag.component';
import {
  LOAI_DE_TAI_LUA_CHON,
  nhanLoaiDeTai,
  nhanLoaiDon,
  nhanNguyenVong,
  nhanTrangThaiDeTai,
} from './de-tai-nhan';

const SO_NGUYEN_VONG_TOI_DA = 5;

/**
 * Tab SV:
 * 1. Banner trạng thái Đề tài & GVHD hiện tại của SV + nút nổi bật «+ Tự đề xuất đề tài mới».
 * 2. Khu «Đề tài tôi tự đề xuất» hiển thị tiến trình 3 bước (Đã gửi → GV xác nhận → Bộ môn duyệt).
 * 3. Khay «Danh sách nguyện vọng của tôi (tối đa 5)» cho phép bấm «+ Chọn nguyện vọng» trực tiếp trên bảng,
 *    đổi thứ tự ưu tiên ↑ ↓ và gửi cập nhật dễ dàng.
 */
@Component({
  selector: 'app-tab-sv',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    FormsModule,
    ReactiveFormsModule,
    NzAlertModule,
    NzButtonModule,
    NzDrawerModule,
    NzEmptyModule,
    NzFormModule,
    NzInputModule,
    NzModalModule,
    NzSelectModule,
    NzTableModule,
    NzTagModule,
    NzTooltipModule,
    TrangThaiTagComponent,
  ],
  template: `
    @if (!hoSoHienTai()) {
      <nz-alert
        nzType="info"
        nzShowIcon
        nzMessage="Bạn chưa có hồ sơ ĐATN trong đợt đang chọn."
        nzDescription="Nếu bạn thuộc đợt khác, hãy chuyển «Đợt làm việc» ở góc trên màn hình."
      />
    } @else if (hoSoHienTai(); as hs) {
      <!-- 1. Tóm tắt đề tài / hành động chính của Sinh viên -->
      @if (hs.tenDeTai) {
        <section class="khung-chinh-thuc">
          <div class="khung-chinh-thuc-dau">
            <div>
              <span class="nhan-khu">Đề tài ĐATN đã được gán cho bạn</span>
              <h3 class="ten-chinh-thuc">{{ hs.tenDeTai }}</h3>
              <div class="thong-tin-gv">
                @if (hs.tenGVHD) {
                  <span><strong>GV hướng dẫn:</strong> {{ hs.tenGVHD }}</span>
                }
                @if (hs.tenGVDD) {
                  <span><strong>GV đọc duyệt:</strong> {{ hs.tenGVDD }}</span>
                }
              </div>
            </div>
            <div class="cum-nut-chinh-thuc">
              <app-trang-thai-tag [trangThai]="hs.trangThai" />
              @if (hs.daCoQuyetDinhGiao) {
                <button nz-button (click)="moDon()">Xin đổi GVHD / đổi đề tài</button>
              }
            </div>
          </div>
        </section>
      } @else {
        <section class="khung-chon-huong">
          <div class="chon-huong-trai">
            <h3>Bạn chưa có đề tài chính thức trong đợt này</h3>
            <p>
              Hãy <strong>chọn tối đa {{ toiDa }} nguyện vọng</strong> trực tiếp ở bảng danh mục đề
              tài mở bên dưới, hoặc <strong>tự đề xuất một đề tài mới</strong> gửi tới giảng viên
              bạn mong muốn được hướng dẫn.
            </p>
          </div>
          <div class="chon-huong-nut">
            @if (coTheDangKy()) {
              <button nz-button nzType="primary" (click)="moTuDeXuat()">
                + Tự đề xuất đề tài mới
              </button>
            } @else {
              <button
                nz-button
                disabled
                nz-tooltip
                nzTooltipTitle="Chỉ đề xuất hoặc đăng ký nguyện vọng khi hồ sơ ở trạng thái Chờ xét và đợt đang mở"
              >
                + Tự đề xuất đề tài mới
              </button>
            }
            @if (hs.daCoQuyetDinhGiao) {
              <button nz-button (click)="moDon()">Xin đổi GVHD / đề tài</button>
            }
          </div>
        </section>
      }

      <!-- Thanh chuyển 3 tab con rõ ràng cho Sinh viên (không phải cuộn dài tìm kiếm) -->
      <nav class="upm-subtabs" role="tablist" aria-label="Các mục đề tài của sinh viên">
        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabCon() === 'danh-muc'"
          [attr.aria-selected]="tabCon() === 'danh-muc'"
          (click)="tabCon.set('danh-muc')"
        >
          <span>1. Danh mục đề tài mở</span>
          <span class="upm-tab-badge upm-tab-badge--calm">{{ deTaiLoc().length }}</span>
        </button>

        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabCon() === 'nguyen-vong'"
          [attr.aria-selected]="tabCon() === 'nguyen-vong'"
          (click)="tabCon.set('nguyen-vong')"
        >
          <span>2. Nguyện vọng đã chọn</span>
          <span class="upm-tab-badge" [class.upm-tab-badge--calm]="chon().length === 0">
            {{ chon().length }}/{{ toiDa }}
          </span>
        </button>

        <button
          type="button"
          role="tab"
          class="upm-subtab"
          [class.is-active]="tabCon() === 'tu-de-xuat'"
          [attr.aria-selected]="tabCon() === 'tu-de-xuat'"
          (click)="tabCon.set('tu-de-xuat')"
        >
          <span>3. Đề tài tự đề xuất</span>
          <span class="upm-tab-badge" [class.upm-tab-badge--calm]="deTaiTuDeXuat().length === 0">
            {{ deTaiTuDeXuat().length }}
          </span>
        </button>
      </nav>

      <!-- TAB 3: Theo dõi đề tài do chính SV tự đề xuất (B04) -->
      <div role="tabpanel" [hidden]="tabCon() !== 'tu-de-xuat'">
        <section class="khu-tu-de-xuat">
          <div class="khu-dau">
            <h4>Đề tài tôi tự đề xuất ({{ deTaiTuDeXuat().length }})</h4>
            @if (coTheDangKy() && !hs.tenDeTai) {
              <button nz-button nzType="primary" nzSize="small" (click)="moTuDeXuat()">
                + Tự đề xuất đề tài mới
              </button>
            }
          </div>
          @if (deTaiTuDeXuat().length === 0) {
            <nz-empty
              nzNotFoundContent="Bạn chưa tự đề xuất đề tài nào. Bấm «+ Tự đề xuất đề tài mới» để gửi đề nghị tới giảng viên."
            />
          } @else {
            <div class="ds-tu-de-xuat">
              @for (d of deTaiTuDeXuat(); track d.id) {
                <div class="the-tu-dx">
                  <div class="the-tu-dx-dau">
                    <div>
                      <strong>{{ d.tenDeTai }}</strong>
                      <div class="phu">
                        GV đề nghị: <strong>{{ d.tenGVDeXuat ?? '—' }}</strong> · Bộ môn:
                        {{ d.tenBoMon }} · Loại: {{ loai(d.loaiDeTai) }}
                      </div>
                    </div>
                    <nz-tag [nzColor]="trangThai(d.trangThaiDuyet).color">
                      {{ nhanChiTietDeXuatSv(d.trangThaiDuyet) }}
                    </nz-tag>
                  </div>

                  <!-- Thanh tiến trình duyệt 3 bước rõ ràng -->
                  <div class="tien-trinh-duyet" aria-label="Tiến trình phê duyệt đề xuất">
                    <div class="nac nac--xong">
                      <span class="nac-so">✓</span>
                      <span>1. SV đã gửi đề xuất</span>
                    </div>
                    <div
                      class="nac"
                      [class.nac--xong]="
                        d.trangThaiDuyet === 'ChoDuyet' || d.trangThaiDuyet === 'DaDuyet'
                      "
                      [class.nac--cho]="d.trangThaiDuyet === 'Nhap'"
                      [class.nac--tu-choi]="d.trangThaiDuyet === 'TuChoi'"
                    >
                      <span class="nac-so">{{
                        d.trangThaiDuyet === 'ChoDuyet' || d.trangThaiDuyet === 'DaDuyet'
                          ? '✓'
                          : d.trangThaiDuyet === 'TuChoi'
                            ? '✕'
                            : '2'
                      }}</span>
                      <span>
                        {{
                          d.trangThaiDuyet === 'Nhap'
                            ? '2. Chờ GV xác nhận nhận hướng dẫn'
                            : d.trangThaiDuyet === 'TuChoi'
                              ? '2. Bị từ chối'
                              : '2. GV đã đồng ý hướng dẫn'
                        }}
                      </span>
                    </div>
                    <div
                      class="nac"
                      [class.nac--xong]="d.trangThaiDuyet === 'DaDuyet'"
                      [class.nac--cho]="d.trangThaiDuyet === 'ChoDuyet'"
                    >
                      <span class="nac-so">{{ d.trangThaiDuyet === 'DaDuyet' ? '✓' : '3' }}</span>
                      <span>
                        {{
                          d.trangThaiDuyet === 'DaDuyet'
                            ? '3. Bộ môn đã duyệt chính thức'
                            : d.trangThaiDuyet === 'ChoDuyet'
                              ? '3. Đang chờ Trưởng Bộ môn duyệt'
                              : '3. Bộ môn phê duyệt'
                        }}
                      </span>
                    </div>
                  </div>
                </div>
              }
            </div>
          }
        </section>
      </div>

      <!-- TAB 2: Khay Nguyện vọng của tôi -->
      <div role="tabpanel" [hidden]="tabCon() !== 'nguyen-vong'">
        <section class="khu-nguyen-vong">
          <div class="khu-dau">
            <div>
              <h4>Nguyện vọng đề tài của tôi ({{ chon().length }}/{{ toiDa }})</h4>
              <p class="goi-y">
                Chọn đề tài ở tab <strong>«1. Danh mục đề tài mở»</strong>, sắp xếp thứ tự ưu tiên
                rồi bấm <strong>«Gửi nguyện vọng»</strong>.
              </p>
            </div>
            @if (coTheDangKy()) {
              <div class="cum-nut-nv">
                @if (coThayDoiNguyenVong()) {
                  <button nz-button nzSize="small" (click)="khoiPhucNguyenVong()">Hoàn tác</button>
                }
                <button
                  nz-button
                  nzType="primary"
                  [disabled]="chon().length === 0 || !coThayDoiNguyenVong()"
                  [nzLoading]="dangGui()"
                  (click)="guiNguyenVong()"
                >
                  Gửi nguyện vọng ({{ chon().length }})
                </button>
              </div>
            }
          </div>

          @if (chon().length === 0 && nguyenVong().length === 0) {
            <div class="nv-trong">
              Chưa chọn nguyện vọng nào.
              <button nz-button nzType="link" type="button" (click)="tabCon.set('danh-muc')">
                Chuyển sang Danh mục đề tài mở để chọn →
              </button>
            </div>
          } @else {
            <div class="ds-nv-chon">
              @for (dtId of chon(); track dtId; let i = $index) {
                @let info = thongTinNguyenVong(dtId);
                <div class="dong-nv-chon">
                  <span class="nv-thu-tu">NV{{ i + 1 }}</span>
                  <div class="nv-noi-dung">
                    <strong>{{ info.tenDeTai }}</strong>
                    @if (info.phu) {
                      <span class="phu"> · {{ info.phu }}</span>
                    }
                  </div>
                  @if (info.trangThaiDaGui; as ttGui) {
                    <nz-tag [nzColor]="nhanNV(ttGui).color">{{ nhanNV(ttGui).label }}</nz-tag>
                  } @else {
                    <nz-tag nzColor="gold">Chưa gửi lưu</nz-tag>
                  }
                  @if (coTheDangKy() && info.trangThaiDaGui !== 'TrungTuyen') {
                    <div class="nv-dieu-khien">
                      <button
                        nz-button
                        nzSize="small"
                        type="button"
                        [disabled]="i === 0"
                        title="Tăng mức ưu tiên"
                        (click)="dichChuyenNv(i, -1)"
                      >
                        ↑
                      </button>
                      <button
                        nz-button
                        nzSize="small"
                        type="button"
                        [disabled]="i === chon().length - 1"
                        title="Giảm mức ưu tiên"
                        (click)="dichChuyenNv(i, 1)"
                      >
                        ↓
                      </button>
                      <button
                        nz-button
                        nzSize="small"
                        nzDanger
                        type="button"
                        title="Bỏ nguyện vọng này"
                        (click)="boChonDeTai(dtId)"
                      >
                        Bỏ
                      </button>
                    </div>
                  }
                </div>
              }
            </div>
          }
        </section>
      </div>

      <!-- TAB 1: Bảng Danh mục đề tài mở -->
      <div role="tabpanel" [hidden]="tabCon() !== 'danh-muc'">
        <div class="khu-dau">
          <h4>Danh mục đề tài mở trong đợt ({{ deTaiLoc().length }})</h4>
          <div class="cum-nut-nv">
            @if (chon().length > 0) {
              <button
                nz-button
                nzType="primary"
                nzSize="small"
                type="button"
                (click)="tabCon.set('nguyen-vong')"
              >
                Xem &amp; Gửi nguyện vọng đã chọn ({{ chon().length }}/{{ toiDa }}) →
              </button>
            }
          </div>
        </div>

        <div class="loc">
          <nz-select
            class="bo-mon"
            nzAllowClear
            nzPlaceHolder="Tất cả bộ môn"
            [ngModel]="boMonLoc()"
            (ngModelChange)="boMonLoc.set($event); tai()"
          >
            @for (b of boMons(); track b.id) {
              <nz-option [nzValue]="b.id" [nzLabel]="b.tenBM" />
            }
          </nz-select>
          <input
            nz-input
            class="o-tim"
            placeholder="Tìm theo tên đề tài, tên giảng viên hướng dẫn..."
            [ngModel]="tuKhoa()"
            (ngModelChange)="tuKhoa.set($event)"
            aria-label="Tìm đề tài"
          />
        </div>

        <nz-table
          #bang
          nzSize="middle"
          [nzData]="deTaiLoc()"
          [nzLoading]="dangTai()"
          [nzPageSize]="15"
          [nzHideOnSinglePage]="true"
        >
          <thead>
            <tr>
              <th>Đề tài</th>
              <th>Bộ môn</th>
              <th>GV hướng dẫn</th>
              <th>Loại</th>
              <th nzAlign="right">Còn chỗ</th>
              <th>Đăng ký nguyện vọng</th>
            </tr>
          </thead>
          <tbody>
            @for (d of bang.data; track d.id) {
              @let thuTu = viTriTrongChon(d.id);
              <tr [class.dong-da-chon]="thuTu > 0">
                <td>
                  <div class="ten-dt">{{ d.tenDeTai }}</div>
                  @if (d.moTa) {
                    <div class="phu">{{ d.moTa }}</div>
                  }
                </td>
                <td>{{ d.tenBoMon }}</td>
                <td>{{ d.tenGVDeXuat ?? '—' }}</td>
                <td>{{ loai(d.loaiDeTai) }}</td>
                <td class="so">
                  <nz-tag [nzColor]="d.daDu ? 'default' : 'green'">
                    {{ d.maxSV - d.soSVDaNhan }}/{{ d.maxSV }} chỗ
                  </nz-tag>
                </td>
                <td class="cot-chon-nv">
                  @if (thuTu > 0) {
                    <nz-tag nzColor="blue">Đã chọn NV{{ thuTu }}</nz-tag>
                    @if (coTheDangKy()) {
                      <button
                        nz-button
                        nzSize="small"
                        nzDanger
                        type="button"
                        (click)="boChonDeTai(d.id)"
                      >
                        Bỏ chọn
                      </button>
                    }
                  } @else if (d.daDu) {
                    <nz-tag nzColor="default">Đã đủ SV</nz-tag>
                  } @else if (coTheDangKy()) {
                    <button
                      nz-button
                      nzSize="small"
                      nzType="primary"
                      nzGhost
                      type="button"
                      [disabled]="chon().length >= toiDa"
                      (click)="themChonDeTai(d.id)"
                    >
                      + Chọn nguyện vọng
                    </button>
                  } @else {
                    <nz-tag [nzColor]="trangThai(d.trangThaiDuyet).color">
                      {{ trangThai(d.trangThaiDuyet).label }}
                    </nz-tag>
                  }
                </td>
              </tr>
            } @empty {
              <tr>
                <td colspan="6">
                  <nz-empty nzNotFoundContent="Chưa có đề tài mở phù hợp trong đợt này." />
                </td>
              </tr>
            }
          </tbody>
        </nz-table>
      </div>
    }

    <nz-drawer
      [nzVisible]="formDeXuat()"
      [nzWidth]="500"
      nzTitle="Tự đề xuất đề tài mới với Giảng viên"
      (nzOnClose)="formDeXuat.set(false)"
    >
      <ng-container *nzDrawerContent>
        <nz-alert
          class="mb-12"
          nzType="info"
          nzShowIcon
          nzMessage="Quy trình duyệt 3 bước: (1) Bạn gửi đề xuất → (2) Giảng viên xác nhận nhận hướng dẫn → (3) Trưởng Bộ môn duyệt chính thức."
        />
        <form nz-form nzLayout="vertical" [formGroup]="formDX" (ngSubmit)="guiDeXuat()">
          <nz-form-item>
            <nz-form-label nzRequired>Giảng viên đề nghị hướng dẫn</nz-form-label>
            <nz-form-control nzErrorTip="Vui lòng chọn giảng viên">
              <nz-select
                formControlName="giangVienDeNghiId"
                nzShowSearch
                nzPlaceHolder="Gõ tên hoặc mã giảng viên để tìm..."
              >
                @for (g of gvs(); track g.id) {
                  <nz-option [nzValue]="g.id" [nzLabel]="g.maGV + ' – ' + g.hoTen" />
                }
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Tên đề tài đề xuất</nz-form-label>
            <nz-form-control nzErrorTip="Từ 1 đến 500 ký tự">
              <input
                nz-input
                formControlName="tenDeTai"
                maxlength="500"
                placeholder="Nhập tên đề tài dự kiến..."
              />
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label>Mô tả mục tiêu / phạm vi dự kiến</nz-form-label>
            <nz-form-control>
              <textarea
                nz-input
                formControlName="moTa"
                rows="3"
                maxlength="4000"
                placeholder="Tóm tắt ngắn gọn công nghệ, bài toán hoặc hướng nghiên cứu để giảng viên dễ xem xét..."
              ></textarea>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Loại đề tài</nz-form-label>
            <nz-form-control>
              <nz-select formControlName="loaiDeTai">
                @for (l of loaiLuaChon; track l.value) {
                  <nz-option [nzValue]="l.value" [nzLabel]="l.label" />
                }
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <div class="nut-drawer">
            <button nz-button type="button" (click)="formDeXuat.set(false)">Hủy</button>
            <button
              nz-button
              nzType="primary"
              type="submit"
              [disabled]="formDX.invalid"
              [nzLoading]="dangGui()"
            >
              Gửi đề xuất cho Giảng viên
            </button>
          </div>
        </form>
      </ng-container>
    </nz-drawer>

    <nz-modal
      [nzVisible]="formDon()"
      nzTitle="Xin đổi GVHD hoặc đổi đề tài"
      nzOkText="Gửi đơn"
      [nzOkDisabled]="donForm.invalid"
      [nzOkLoading]="dangGui()"
      (nzOnCancel)="formDon.set(false)"
      (nzOnOk)="guiDon()"
    >
      <ng-container *nzModalContent>
        <p class="goi-y">
          Đơn chỉ áp dụng sau khi hồ sơ đã có quyết định giao. Trưởng Bộ môn sẽ xem xét và ghi quyết
          định điều chỉnh.
        </p>
        <form nz-form nzLayout="vertical" [formGroup]="donForm">
          <nz-form-item>
            <nz-form-label nzRequired>Loại đơn</nz-form-label>
            <nz-form-control>
              <nz-select formControlName="loaiDon">
                <nz-option nzValue="DoiGVHD" [nzLabel]="nhanDon('DoiGVHD')" />
                <nz-option nzValue="DoiDeTai" [nzLabel]="nhanDon('DoiDeTai')" />
              </nz-select>
            </nz-form-control>
          </nz-form-item>
          <nz-form-item>
            <nz-form-label nzRequired>Lý do / nội dung đề nghị</nz-form-label>
            <nz-form-control nzErrorTip="Từ 1 đến 4000 ký tự">
              <textarea nz-input formControlName="noiDung" rows="4" maxlength="4000"></textarea>
            </nz-form-control>
          </nz-form-item>
        </form>
      </ng-container>
    </nz-modal>
  `,
  styles: `
    .khung-chinh-thuc {
      padding: 16px 18px;
      border-radius: 12px;
      border: 1px solid #bbf7d0;
      background: #f0fdf4;
      margin-bottom: 16px;
    }
    .khung-chinh-thuc-dau {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: flex-start;
      gap: 12px;
    }
    .nhan-khu {
      font-size: 12px;
      font-weight: 600;
      color: #15803d;
    }
    .ten-chinh-thuc {
      margin: 4px 0 6px;
      font-size: 16px;
      font-weight: 700;
      color: #14532d;
    }
    .thong-tin-gv {
      display: flex;
      flex-wrap: wrap;
      gap: 16px;
      font-size: 13px;
      color: #166534;
    }
    .cum-nut-chinh-thuc {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
    }

    .khung-chon-huong {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 14px;
      padding: 16px 18px;
      border-radius: 10px;
      border: 1px solid #dfd390;
      border-left: 4px solid var(--utc2-gold, #f5d033);
      background: var(--utc2-gold-cream, #fcf9e3);
      margin-bottom: 16px;
    }
    .chon-huong-trai {
      max-width: 680px;
    }
    .chon-huong-trai h3 {
      margin: 0 0 4px;
      font-size: 15.5px;
      font-weight: 700;
      color: #162b4d;
    }
    .chon-huong-trai p {
      margin: 0;
      font-size: 13px;
      color: #334155;
      line-height: 1.45;
    }
    .chon-huong-nut {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
    }

    .khu-tu-de-xuat {
      padding: 14px 16px;
      border-radius: 11px;
      border: 1px solid var(--upm-border);
      background: #ffffff;
      margin-bottom: 16px;
    }
    .khu-dau {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      margin-bottom: 10px;
    }
    .khu-dau h4 {
      margin: 0;
      font-size: 14.5px;
      font-weight: 700;
    }
    .ds-tu-de-xuat {
      display: grid;
      gap: 10px;
    }
    .the-tu-dx {
      padding: 12px 14px;
      border-radius: 9px;
      border: 1px solid #e2e8f0;
      background: #f8fafc;
    }
    .the-tu-dx-dau {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: flex-start;
      gap: 8px;
      margin-bottom: 10px;
    }
    .tien-trinh-duyet {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
      gap: 8px;
    }
    .nac {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 6px 10px;
      border-radius: 7px;
      border: 1px solid #e2e8f0;
      background: #fff;
      font-size: 12.5px;
      color: var(--upm-muted);
    }
    .nac-so {
      display: inline-grid;
      place-items: center;
      width: 20px;
      height: 20px;
      border-radius: 50%;
      background: #e2e8f0;
      font-size: 11px;
      font-weight: 700;
      flex: 0 0 auto;
    }
    .nac--xong {
      border-color: #bbf7d0;
      background: #f0fdf4;
      color: #166534;
    }
    .nac--xong .nac-so {
      background: #15803d;
      color: #fff;
    }
    .nac--cho {
      border-color: #fcd34d;
      background: #fffbeb;
      color: #92400e;
      font-weight: 600;
    }
    .nac--cho .nac-so {
      background: #f59e0b;
      color: #fff;
    }
    .nac--tu-choi {
      border-color: #fecaca;
      background: #fef2f2;
      color: #991b1b;
    }
    .nac--tu-choi .nac-so {
      background: #dc2626;
      color: #fff;
    }

    .khu-nguyen-vong {
      padding: 14px 16px;
      border-radius: 11px;
      border: 1px solid var(--upm-border);
      background: #ffffff;
      margin-bottom: 16px;
    }
    .cum-nut-nv {
      display: flex;
      gap: 8px;
      align-items: center;
    }
    .nv-trong {
      padding: 12px;
      border-radius: 8px;
      border: 1px dashed #cbd5e1;
      background: #f8fafc;
      color: var(--upm-muted);
      font-size: 13px;
    }
    .ds-nv-chon {
      display: grid;
      gap: 8px;
    }
    .dong-nv-chon {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 10px;
      padding: 8px 12px;
      border-radius: 8px;
      border: 1px solid #dfd390;
      background: var(--utc2-gold-cream, #fcf9e3);
    }
    .nv-thu-tu {
      padding: 2px 8px;
      border-radius: 6px;
      background: var(--upm-primary);
      color: #fff;
      font-size: 12px;
      font-weight: 700;
    }
    .nv-noi-dung {
      flex: 1;
      min-width: 200px;
      font-size: 13.5px;
    }
    .nv-dieu-khien {
      display: flex;
      gap: 4px;
    }

    .mt-16 {
      margin-top: 16px;
    }
    .mb-12 {
      display: block;
      margin-bottom: 12px;
    }
    .loc {
      display: flex;
      flex-wrap: wrap;
      gap: 8px;
      margin-bottom: 12px;
      align-items: center;
    }
    .bo-mon {
      width: 240px;
    }
    .o-tim {
      flex: 1;
      min-width: 240px;
      max-width: 420px;
    }
    .ten-dt {
      font-weight: 600;
    }
    .dong-da-chon td {
      background: var(--utc2-gold-soft, #fef9c3) !important;
    }
    .cot-chon-nv {
      white-space: nowrap;
    }
    .so {
      text-align: right;
    }
    .phu,
    .goi-y {
      color: var(--upm-muted);
      font-size: 12.5px;
      margin: 2px 0 0;
    }
    .nut-drawer {
      display: flex;
      justify-content: flex-end;
      gap: 8px;
      margin-top: 12px;
    }
  `,
})
export class TabSvComponent {
  readonly dotId = input.required<number>();

  private readonly api = inject(DeTaiService);
  private readonly hoSoApi = inject(HoSoCuaToiService);
  private readonly viecCho = inject(ViecChoXuLyService);
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly toiDa = SO_NGUYEN_VONG_TOI_DA;
  protected readonly loai = nhanLoaiDeTai;
  protected readonly trangThai = nhanTrangThaiDeTai;
  protected readonly nhanNV = nhanNguyenVong;
  protected readonly nhanDon = nhanLoaiDon;
  protected readonly loaiLuaChon = LOAI_DE_TAI_LUA_CHON;

  protected readonly hoSoHienTai = signal<HoSoCuaToiXetGiaoItem | null>(null);
  protected readonly deTais = signal<DeTaiItem[]>([]);
  protected readonly deTaiTuDeXuat = signal<DeTaiItem[]>([]);
  protected readonly boMons = signal<{ id: number; tenBM: string }[]>([]);
  protected readonly boMonLoc = signal<number | null>(null);
  protected readonly tuKhoa = signal('');
  protected readonly dangTai = signal(false);
  protected readonly nguyenVong = signal<NguyenVongItem[]>([]);
  protected readonly chon = signal<number[]>([]);
  protected readonly gvs = signal<GiangVienTomTat[]>([]);
  protected readonly dangGui = signal(false);
  protected readonly formDeXuat = signal(false);
  protected readonly formDon = signal(false);
  protected readonly tabCon = signal<'danh-muc' | 'nguyen-vong' | 'tu-de-xuat'>('danh-muc');

  protected readonly coTheDangKy = computed(() => {
    const hs = this.hoSoHienTai();
    return !!hs && hs.trangThai === 'CHO_XET' && !hs.tenDeTai;
  });

  protected readonly deTaiLoc = computed(() => {
    const q = this.tuKhoa().trim().toLowerCase();
    if (!q) return this.deTais();
    return this.deTais().filter(
      (d) =>
        d.tenDeTai.toLowerCase().includes(q) ||
        (d.tenGVDeXuat ?? '').toLowerCase().includes(q) ||
        d.tenBoMon.toLowerCase().includes(q),
    );
  });

  protected readonly coThayDoiNguyenVong = computed(() => {
    const daGui = this.nguyenVong().map((n) => n.deTaiId);
    const nhap = this.chon();
    if (daGui.length !== nhap.length) return nhap.length > 0;
    return nhap.some((id, idx) => id !== daGui[idx]);
  });

  protected readonly formDX = this.fb.group({
    giangVienDeNghiId: [0, [Validators.required, Validators.min(1)]],
    tenDeTai: ['', [Validators.required, Validators.maxLength(500)]],
    moTa: [''],
    loaiDeTai: ['LyThuyet', Validators.required],
  });

  protected readonly donForm = this.fb.group({
    loaiDon: ['DoiGVHD', Validators.required],
    noiDung: ['', [Validators.required, Validators.maxLength(4000)]],
  });

  constructor() {
    effect(() => {
      const dotId = this.dotId();
      untracked(() => {
        this.napToanBo(dotId);
      });
    });
  }

  protected nhanChiTietDeXuatSv(tt: string): string {
    switch (tt) {
      case 'Nhap':
        return 'Đang chờ Giảng viên xác nhận';
      case 'ChoDuyet':
        return 'GV đã nhận · Chờ Bộ môn duyệt';
      case 'DaDuyet':
        return 'Đã duyệt chính thức';
      case 'TuChoi':
        return 'Đã từ chối';
      default:
        return tt;
    }
  }

  protected viTriTrongChon(deTaiId: number): number {
    return this.chon().indexOf(deTaiId) + 1;
  }

  protected themChonDeTai(deTaiId: number): void {
    const cur = this.chon();
    if (cur.includes(deTaiId) || cur.length >= this.toiDa) return;
    this.chon.set([...cur, deTaiId]);
  }

  protected boChonDeTai(deTaiId: number): void {
    this.chon.set(this.chon().filter((id) => id !== deTaiId));
  }

  protected dichChuyenNv(index: number, delta: -1 | 1): void {
    const next = [...this.chon()];
    const target = index + delta;
    if (target < 0 || target >= next.length) return;
    const tmp = next[index];
    next[index] = next[target];
    next[target] = tmp;
    this.chon.set(next);
  }

  protected khoiPhucNguyenVong(): void {
    this.chon.set(this.nguyenVong().map((n) => n.deTaiId));
  }

  protected thongTinNguyenVong(deTaiId: number): {
    tenDeTai: string;
    phu: string;
    trangThaiDaGui: string | null;
  } {
    const dt = this.deTais().find((x) => x.id === deTaiId);
    const nv = this.nguyenVong().find((x) => x.deTaiId === deTaiId);
    return {
      tenDeTai: dt?.tenDeTai ?? nv?.tenDeTai ?? `Đề tài #${deTaiId}`,
      phu: dt ? `${dt.tenBoMon}${dt.tenGVDeXuat ? ' · GV: ' + dt.tenGVDeXuat : ''}` : '',
      trangThaiDaGui: nv?.trangThai ?? null,
    };
  }

  protected moTuDeXuat(): void {
    this.formDX.reset({ giangVienDeNghiId: 0, tenDeTai: '', moTa: '', loaiDeTai: 'LyThuyet' });
    this.formDeXuat.set(true);
  }

  protected moDon(): void {
    this.donForm.reset({ loaiDon: 'DoiGVHD', noiDung: '' });
    this.formDon.set(true);
  }

  protected guiNguyenVong(): void {
    const id = this.hoSoHienTai()?.svTrongDotId;
    if (!id || this.chon().length === 0) return;
    this.dangGui.set(true);
    this.api
      .svNguyenVongDangKy({ id, body: { deTaiIds: this.chon() } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.dangGui.set(false);
          this.nguyenVong.set(ds);
          this.chon.set(ds.map((n) => n.deTaiId));
          this.message.success('Đã lưu danh sách nguyện vọng. Giảng viên hướng dẫn sẽ xem xét.');
        },
        error: () => this.dangGui.set(false),
      });
  }

  protected guiDeXuat(): void {
    const id = this.hoSoHienTai()?.svTrongDotId;
    if (!id || this.formDX.invalid) return;
    const v = this.formDX.getRawValue();
    this.dangGui.set(true);
    this.api
      .deTaiSvDeXuat({
        body: {
          svTrongDotId: id,
          giangVienDeNghiId: v.giangVienDeNghiId,
          tenDeTai: v.tenDeTai.trim(),
          moTa: v.moTa.trim() || null,
          loaiDeTai: v.loaiDeTai as never,
        },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangGui.set(false);
          this.formDeXuat.set(false);
          this.tabCon.set('tu-de-xuat');
          this.message.success(
            'Đã gửi đề xuất! Bạn có thể theo dõi tiến trình xác nhận ngay tại tab «3. Đề tài tự đề xuất».',
          );
          this.taiDeTaiTuDeXuat();
          this.viecCho.lamMoi();
        },
        error: () => this.dangGui.set(false),
      });
  }

  protected guiDon(): void {
    const id = this.hoSoHienTai()?.svTrongDotId;
    if (!id || this.donForm.invalid) return;
    const v = this.donForm.getRawValue();
    this.dangGui.set(true);
    this.api
      .svDonDieuChinhTao({ id, body: { loaiDon: v.loaiDon as never, noiDung: v.noiDung.trim() } })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangGui.set(false);
          this.formDon.set(false);
          this.message.success('Đã gửi đơn điều chỉnh. Trưởng Bộ môn sẽ xem xét.');
        },
        error: () => this.dangGui.set(false),
      });
  }

  protected tai(): void {
    this.dangTai.set(true);
    this.api
      .deTaiDanhSach({ dotId: this.dotId(), boMonId: this.boMonLoc() ?? undefined })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => {
          this.deTais.set(ds);
          this.dangTai.set(false);
        },
        error: () => this.dangTai.set(false),
      });
  }

  private napToanBo(dotId: number): void {
    this.hoSoApi
      .hoSoCuaToiXetGiao()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ds) => {
        const hs = ds.find((x) => x.dotId === dotId) ?? null;
        this.hoSoHienTai.set(hs);
        if (!hs) {
          this.nguyenVong.set([]);
          this.chon.set([]);
          this.deTaiTuDeXuat.set([]);
          return;
        }
        this.api
          .deTaiGvDeNghi({ dotId })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((g) => this.gvs.set(g));
        this.api
          .deTaiBoMon({ dotId })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((b) => this.boMons.set(b));
        this.api
          .svNguyenVongLay({ id: hs.svTrongDotId })
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((ns) => {
            this.nguyenVong.set(ns);
            this.chon.set(ns.map((n) => n.deTaiId));
          });
        this.taiDeTaiTuDeXuat();
      });
    this.tai();
  }

  private taiDeTaiTuDeXuat(): void {
    this.api
      .deTaiCuaToi({ dotId: this.dotId() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (ds) => this.deTaiTuDeXuat.set(ds),
        error: () => this.deTaiTuDeXuat.set([]),
      });
  }
}
