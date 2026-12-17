import { DatePipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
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

import type { BangDiemVaDieuKienCuaToiItem } from '../../api/models/bang-diem-va-dieu-kien-cua-toi-item';
import type { HoSoCuaToiDongThoiGianItem } from '../../api/models/ho-so-cua-toi-dong-thoi-gian-item';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { HoSoDongThoiGianSuKien } from '../../api/models/ho-so-dong-thoi-gian-su-kien';
import type { LoaiDon } from '../../api/models/loai-don';
import { DonTuTongQuatService } from '../../api/services/don-tu-tong-quat.service';
import { HoSoCuaToiService } from '../../api/services/ho-so-cua-toi.service';
import { PhucKhaoService } from '../../api/services/phuc-khao.service';
import { SnapshotXetGiaoComponent } from '../../shared/components/snapshot-xet-giao/snapshot-xet-giao.component';
import { TrangThaiTagComponent } from '../../shared/components/trang-thai-tag/trang-thai-tag.component';
import { nhanTrangThaiDon } from '../dot-datn/dot-datn-nhan';
import { thongBaoLoi } from '../dot-datn/hoi-dong.page';
import { tenLoaiDon } from '../quan-ly-pdt/quan-ly-pdt.helpers';
import { nhanLoaiBan } from '../quyen/quyen-nhan';

import { DangKyLamLaiComponent } from './dang-ky-lam-lai.component';

export type TabHoSoSv = 'ho-so' | 'dieu-kien' | 'bang-diem';

/**
 * Sinh viên: Hồ sơ ĐATN của tôi.
 * Chia 3 tab chuyển đổi trực quan ở đầu trang (thay vì bắt cuộn dài tìm phần ẩn bên dưới):
 * 1) Hồ sơ đợt ĐATN & Kết quả xét giao
 * 2) Tự kiểm tra điều kiện ĐATN (G1–G3 & K1–K6)
 * 3) Bảng điểm học phần theo từng học kỳ (chuẩn giao diện XemBangDiem UTC2)
 */
@Component({
  selector: 'app-ket-qua-xet-giao-page',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    RouterLink,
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
        <h2>Hồ sơ ĐATN, xét điều kiện &amp; bảng điểm</h2>
        <p>
          Chuyển qua lại giữa các tab bên dưới để theo dõi hồ sơ trong đợt ĐATN, đối chiếu điều kiện
          quy chế (G1–G3, K1–K6) và tra cứu bảng điểm từng học kỳ.
        </p>
      </div>
    </section>

    <nav class="upm-subtabs" role="tablist" aria-label="Các mục hồ sơ ĐATN của sinh viên">
      <button
        type="button"
        role="tab"
        class="upm-subtab"
        [class.is-active]="tabDangXem() === 'ho-so'"
        [attr.aria-selected]="tabDangXem() === 'ho-so'"
        (click)="chonTab('ho-so')"
      >
        <span>1. Hồ sơ đợt ĐATN</span>
        <span class="upm-tab-badge" [class.upm-tab-badge--calm]="hoSo().length === 0">
          {{ hoSo().length }}
        </span>
      </button>

      <button
        type="button"
        role="tab"
        class="upm-subtab"
        [class.is-active]="tabDangXem() === 'dieu-kien'"
        [attr.aria-selected]="tabDangXem() === 'dieu-kien'"
        (click)="chonTab('dieu-kien')"
      >
        <span>2. Tự kiểm tra điều kiện (G1–G3, K1–K6)</span>
        @if (bangDiem(); as bd) {
          @if (bd.duDieuKienLamDATN) {
            <span class="upm-tab-badge upm-tab-badge--ok">Đủ ĐK</span>
          } @else {
            <span class="upm-tab-badge upm-tab-badge--err">Chưa đủ ĐK</span>
          }
        }
      </button>

      <button
        type="button"
        role="tab"
        class="upm-subtab"
        [class.is-active]="tabDangXem() === 'bang-diem'"
        [attr.aria-selected]="tabDangXem() === 'bang-diem'"
        (click)="chonTab('bang-diem')"
      >
        <span>3. Bảng điểm học phần</span>
        @if (bangDiem(); as bd) {
          <span class="upm-tab-badge upm-tab-badge--calm">{{ bd.hocKys.length }} HK</span>
        }
      </button>
    </nav>

    <nz-spin [nzSpinning]="dangTai()">
      <!-- ===================== TAB 1: HỒ SƠ TRONG ĐỢT ĐATN ===================== -->
      <div role="tabpanel" [hidden]="tabDangXem() !== 'ho-so'">
        @for (h of hoSo(); track h.svTrongDotId) {
          <nz-card class="ho-so" [nzTitle]="tieuDe" [nzExtra]="hanhDong">
            <ng-template #tieuDe>
              {{ h.tenDot }}
              <span class="phu"> · {{ h.maDot }} · {{ h.maCTDT }} – {{ h.tenCTDT }}</span>
            </ng-template>
            <ng-template #hanhDong>
              <div class="cum-nut-extra">
                <app-trang-thai-tag [trangThai]="h.trangThai" />
                @if (h.trangThai === 'PHAI_LAM_LAI' || h.trangThai === 'KHONG_DU_DK') {
                  <button nz-button nzType="primary" nzSize="small" (click)="moLamLai(h)">
                    Đăng ký làm lại
                  </button>
                }
                @if (h.coTheKhieuNai) {
                  <button nz-button nzType="primary" nzGhost nzSize="small" (click)="moKhieuNai(h)">
                    Khiếu nại kết quả
                  </button>
                }
                @if (h.trangThai === 'DANG_THUC_HIEN') {
                  <button nz-button nzSize="small" (click)="moTamDung(h)">Xin tạm dừng</button>
                }
                @if (
                  h.trangThai === 'DAT' ||
                  h.trangThai === 'KHONG_DAT' ||
                  h.trangThai === 'CHO_BAN_CUOI' ||
                  h.trangThai === 'PHAI_LAM_LAI'
                ) {
                  <button nz-button nzSize="small" (click)="moPhucKhao(h)">Phúc khảo điểm</button>
                }
              </div>
            </ng-template>

            @if (h.tenDeTai || h.tenGVHD || h.tenGVDD) {
              <div class="thong-tin-de-tai-ho-so">
                @if (h.tenDeTai) {
                  <div><strong>Đề tài:</strong> {{ h.tenDeTai }}</div>
                }
                @if (h.tenGVHD) {
                  <div><strong>GV hướng dẫn:</strong> {{ h.tenGVHD }}</div>
                }
                @if (h.tenGVDD) {
                  <div><strong>GV đọc duyệt:</strong> {{ h.tenGVDD }}</div>
                }
              </div>
            }

            <div class="loi-tat-sv">
              <span class="nhan-lt">Thao tác theo bước:</span>
              <a nz-button nzSize="small" nzType="primary" nzGhost routerLink="/de-tai"
                >Đề tài &amp; nguyện vọng</a
              >
              <a nz-button nzSize="small" routerLink="/tien-do">Báo cáo tiến độ 3 mốc</a>
              <a nz-button nzSize="small" routerLink="/quyen">Nộp quyển &amp; bản cuối</a>
              <a nz-button nzSize="small" routerLink="/lich-cua-toi">Lịch bảo vệ của tôi</a>
            </div>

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
            <nz-card class="ho-so">
              <nz-empty nzNotFoundContent="Bạn chưa có hồ sơ trong đợt ĐATN nào." />
              @if (bangDiem()) {
                <div class="goi-y-chuyen-tab">
                  <button
                    nz-button
                    nzType="primary"
                    nzGhost
                    type="button"
                    (click)="chonTab('dieu-kien')"
                  >
                    Xem Tự kiểm tra điều kiện ĐATN →
                  </button>
                  <button nz-button type="button" (click)="chonTab('bang-diem')">
                    Xem Bảng điểm học phần →
                  </button>
                </div>
              }
            </nz-card>
          }
        }
      </div>

      <!-- ===================== TAB 2: TỰ KIỂM TRA ĐIỀU KIỆN ĐATN ===================== -->
      <div role="tabpanel" [hidden]="tabDangXem() !== 'dieu-kien'">
        @if (bangDiem(); as bd) {
          <nz-card class="ho-so" [nzTitle]="tieuDeSv" [nzExtra]="nhanQuyChe">
            <ng-template #tieuDeSv>
              <strong>{{ bd.hoTen }}</strong>
              <span class="phu">
                · MSSV: {{ bd.maSV }} · Khóa {{ bd.khoaHoc }} · {{ bd.maCTDT }} – {{ bd.tenCTDT }}
              </span>
            </ng-template>
            <ng-template #nhanQuyChe>
              <nz-tag nzColor="blue">Quy chế {{ bd.maRuleSet }}</nz-tag>
              <nz-tag>{{ bd.hocKys.length }} học kỳ</nz-tag>
            </ng-template>

            <div class="thong-ke-luoi">
              <div class="o-thong-ke">
                <span class="nhan-tk">Tín chỉ tích lũy / đã học</span>
                <strong class="gia-tri-tk">
                  {{ bd.tongTCDaTichLuy }} / {{ bd.tongTCDaHoc }} TC
                </strong>
                <span class="phu-tk">CTĐT yêu cầu: {{ bd.tongTCYeuCau }} TC</span>
              </div>
              <div class="o-thong-ke">
                <span class="nhan-tk">Tín chỉ nợ môn đã học</span>
                <strong class="gia-tri-tk" [class.canh-bao]="bd.tcNoMonDaHoc > 0">
                  {{ bd.tcNoMonDaHoc }} TC
                </strong>
                <span class="phu-tk">
                  {{
                    bd.tcNoMonDaHoc === 0
                      ? 'Không nợ môn nào đã học'
                      : 'Các học phần điểm F (< 4,0)'
                  }}
                </span>
              </div>
              <div class="o-thong-ke">
                <span class="nhan-tk">TC chưa tích lũy toàn CTĐT</span>
                <strong
                  class="gia-tri-tk"
                  [class.canh-bao]="bd.tcChuaTichLuy > bd.maxTCChuaTichLuy"
                >
                  {{ bd.tcChuaTichLuy }} TC
                </strong>
                <span class="phu-tk">Ngưỡng nhận ĐATN: ≤ {{ bd.maxTCChuaTichLuy }} TC</span>
              </div>
              <div class="o-thong-ke">
                <span class="nhan-tk">Điểm TB tích lũy (GPA)</span>
                <strong class="gia-tri-tk">
                  Hệ 10: {{ bd.gpaTichLuyHe10 | number: '1.2-2' }} · Hệ 4:
                  {{ bd.gpaTichLuyHe4 | number: '1.2-2' }}
                </strong>
                <span class="phu-tk">
                  Ngưỡng bảo vệ / tốt nghiệp: ≥ {{ bd.gpaBaoVeMin | number: '1.2-2' }} (hệ 4)
                </span>
              </div>
            </div>

            <div class="xet-dk-luoi">
              <div class="khung-dk">
                <div class="khung-dk-dau">
                  <h4>1. Điều kiện nhận làm ĐATN (G1–G3)</h4>
                  @if (bd.duDieuKienLamDATN) {
                    <nz-tag nzColor="success">Đủ điều kiện làm ĐATN</nz-tag>
                  } @else {
                    <nz-tag nzColor="error">Chưa đủ điều kiện làm ĐATN</nz-tag>
                  }
                </div>
                <p class="tom-tat-dk">{{ bd.lyDoLamDATN }}</p>
                <ul class="ds-luat">
                  @for (dk of bd.dieuKienLamDATN; track dk.maLuat) {
                    <li>
                      <div class="dong-luat">
                        <strong>{{ dk.tenDieuKien }}</strong>
                        @if (dk.dat) {
                          <nz-tag nzColor="success">Đạt</nz-tag>
                        } @else {
                          <nz-tag nzColor="error">Chưa đạt</nz-tag>
                        }
                      </div>
                      <div class="ly-do-luat">{{ dk.lyDo }}</div>
                    </li>
                  }
                </ul>

                @if (bd.hocPhanChuaTichLuy.length > 0) {
                  <div class="chua-tl-wrap">
                    <button
                      nz-button
                      nzSize="small"
                      type="button"
                      (click)="hienHocPhanChuaTichLuy.set(!hienHocPhanChuaTichLuy())"
                    >
                      {{
                        hienHocPhanChuaTichLuy()
                          ? 'Ẩn danh sách học phần CTĐT chưa tích lũy'
                          : 'Xem chi tiết học phần CTĐT chưa tích lũy (' +
                            bd.hocPhanChuaTichLuy.length +
                            ' HP)'
                      }}
                    </button>
                    @if (hienHocPhanChuaTichLuy()) {
                      <table class="bang-nho">
                        <thead>
                          <tr>
                            <th>Mã HP</th>
                            <th>Tên học phần</th>
                            <th>Số TC</th>
                            <th>Ghi chú</th>
                          </tr>
                        </thead>
                        <tbody>
                          @for (c of bd.hocPhanChuaTichLuy; track c.maHP) {
                            <tr [class.loai-tru]="c.biLoaiTru">
                              <td>{{ c.maHP }}</td>
                              <td>{{ c.tenHP }}</td>
                              <td>{{ c.soTC }}</td>
                              <td>{{ c.lyDo }}</td>
                            </tr>
                          }
                        </tbody>
                      </table>
                    }
                  </div>
                }
              </div>

              <div class="khung-dk">
                <div class="khung-dk-dau">
                  <h4>2. Điều kiện bảo vệ ĐATN (K1–K6)</h4>
                  @if (bd.ketLuanBaoVe === 'DU_DK_BAO_VE') {
                    <nz-tag nzColor="success">Đủ điều kiện bảo vệ</nz-tag>
                  } @else if (bd.duDieuKienBaoVeHocTap) {
                    <nz-tag nzColor="processing">Đủ ĐK học tập · Chờ nộp quyển</nz-tag>
                  } @else {
                    <nz-tag nzColor="warning">Chưa đủ điều kiện bảo vệ</nz-tag>
                  }
                </div>
                <p class="tom-tat-dk">{{ bd.lyDoBaoVe }}</p>
                <ul class="ds-luat">
                  @for (dk of bd.dieuKienBaoVe; track dk.maLuat) {
                    <li>
                      <div class="dong-luat">
                        <strong>{{ dk.tenDieuKien }}</strong>
                        @if (dk.dat === true) {
                          <nz-tag nzColor="success">Đạt</nz-tag>
                        } @else if (dk.dat === false) {
                          <nz-tag nzColor="error">Chưa đạt</nz-tag>
                        } @else {
                          <nz-tag nzColor="default">Chờ xét quyển</nz-tag>
                        }
                      </div>
                      <div class="ly-do-luat">{{ dk.lyDo }}</div>
                    </li>
                  }
                </ul>
              </div>
            </div>
          </nz-card>
        } @else if (!dangTai()) {
          <nz-empty nzNotFoundContent="Chưa tải được dữ liệu xét điều kiện." />
        }
      </div>

      <!-- ===================== TAB 3: BẢNG ĐIỂM HỌC PHẦN (CHUẨN XEMBANGDIEM UTC2) ===================== -->
      <div role="tabpanel" [hidden]="tabDangXem() !== 'bang-diem'">
        @if (bangDiem(); as bd) {
          <nz-card class="ho-so bang-diem-card" [nzTitle]="tieuDeBangDiem" [nzExtra]="tomTatGpa">
            <ng-template #tieuDeBangDiem>
              <span>Bảng điểm các môn học theo từng học kỳ</span>
            </ng-template>
            <ng-template #tomTatGpa>
              <span class="phu">
                Tích lũy: <strong>{{ bd.tongTCDaTichLuy }}/{{ bd.tongTCYeuCau }} TC</strong> · GPA
                hệ 10: <strong>{{ bd.gpaTichLuyHe10 | number: '1.2-2' }}</strong> · GPA hệ 4:
                <strong>{{ bd.gpaTichLuyHe4 | number: '1.2-2' }}</strong>
              </span>
            </ng-template>

            @for (hk of bd.hocKys; track hk.hocKy) {
              <div class="khoi-hoc-ky">
                <div class="tieu-de-hk">{{ hk.tenHocKy }}</div>
                <div class="bang-cuon">
                  <table class="bang-diem-gtvt">
                    <thead>
                      <tr>
                        <th class="cot-stt">STT</th>
                        <th>Môn học</th>
                        <th class="cot-so">Số TC</th>
                        <th class="cot-so">Hệ 10</th>
                        <th class="cot-so">Điểm chữ</th>
                        <th class="cot-so">Hệ 4</th>
                        <th class="cot-tt">Kết quả</th>
                      </tr>
                    </thead>
                    <tbody>
                      @for (m of hk.monHocs; track m.stt) {
                        <tr>
                          <td class="cot-stt">{{ m.stt }}</td>
                          <td>
                            <span class="ten-mon">{{ m.tenHP }}</span>
                            @if (!m.tinhDiem) {
                              <span class="ghi-chu-mon">(không tính GPA)</span>
                            }
                          </td>
                          <td class="cot-so">{{ m.soTC }}</td>
                          <td class="cot-so">{{ m.diem10 ?? '—' }}</td>
                          <td class="cot-so">{{ m.diemChu ?? '—' }}</td>
                          <td class="cot-so">{{ m.diem4 ?? '—' }}</td>
                          <td class="cot-tt">
                            @if (m.trangThaiDiem === 'Dat' || m.trangThaiDiem === 'R') {
                              <nz-tag nzColor="success">Đạt</nz-tag>
                            } @else {
                              <nz-tag nzColor="error">Chưa đạt</nz-tag>
                            }
                          </td>
                        </tr>
                      }
                    </tbody>
                    <tfoot>
                      <tr class="dong-tong">
                        <td colspan="2"><strong>Tổng học kỳ</strong></td>
                        <td class="cot-so">
                          <strong>{{ hk.tongTC }}</strong>
                        </td>
                        <td class="cot-so">
                          <strong>{{
                            hk.diemTBHe10 !== null && hk.diemTBHe10 !== undefined
                              ? (hk.diemTBHe10 | number: '1.2-2')
                              : '—'
                          }}</strong>
                        </td>
                        <td></td>
                        <td class="cot-so">
                          <strong>{{
                            hk.diemTBHe4 !== null && hk.diemTBHe4 !== undefined
                              ? (hk.diemTBHe4 | number: '1.2-2')
                              : '—'
                          }}</strong>
                        </td>
                        <td></td>
                      </tr>
                    </tfoot>
                  </table>
                </div>
              </div>
            } @empty {
              <nz-empty nzNotFoundContent="Chưa có dữ liệu điểm môn học." />
            }
          </nz-card>
        } @else if (!dangTai()) {
          <nz-empty nzNotFoundContent="Chưa có dữ liệu bảng điểm." />
        }
      </div>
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
          Trình bày lý do học phần đã có điểm mới hoặc kết quả phúc khảo. Phòng Đào tạo sẽ xử lý và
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

    <nz-modal
      [nzVisible]="dangTamDung() !== null"
      nzTitle="Xin tạm dừng ĐATN"
      nzOkText="Gửi đơn tạm dừng"
      [nzOkDisabled]="!noiDungTamDung().trim()"
      [nzOkLoading]="dangGui()"
      (nzOnCancel)="dangTamDung.set(null)"
      (nzOnOk)="guiTamDung()"
    >
      <ng-container *nzModalContent>
        <p>
          Trình bày lý do bất khả kháng như ốm đau hoặc hoàn cảnh gia đình. Đơn xin tạm dừng sẽ được
          chuyển tới Phòng Đào tạo xem xét.
        </p>
        <textarea
          nz-input
          rows="5"
          maxlength="4000"
          aria-label="Nội dung xin tạm dừng"
          [ngModel]="noiDungTamDung()"
          (ngModelChange)="noiDungTamDung.set($event)"
        ></textarea>
      </ng-container>
    </nz-modal>

    <nz-modal
      [nzVisible]="dangPhucKhao() !== null"
      nzTitle="Đơn phúc khảo điểm bảo vệ"
      nzOkText="Gửi đơn phúc khảo"
      [nzOkDisabled]="!noiDungPhucKhao().trim()"
      [nzOkLoading]="dangGui()"
      (nzOnCancel)="dangPhucKhao.set(null)"
      (nzOnOk)="guiPhucKhao()"
    >
      <ng-container *nzModalContent>
        <p>
          Trình bày lý do đề nghị phúc khảo điểm bảo vệ ĐATN. Đơn được gửi trong thời hạn quy định
          sau khi chốt điểm để Phòng Đào tạo xử lý.
        </p>
        <textarea
          nz-input
          rows="5"
          maxlength="4000"
          aria-label="Nội dung phúc khảo"
          [ngModel]="noiDungPhucKhao()"
          (ngModelChange)="noiDungPhucKhao.set($event)"
        ></textarea>
      </ng-container>
    </nz-modal>

    <app-dang-ky-lam-lai [hoSo]="lamLai()" (dong)="lamLai.set(null)" (daDangKy)="daLamLai()" />
  `,
  styles: `
    .ho-so {
      margin-bottom: 16px;
    }
    .cum-nut-extra {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 6px;
    }
    .loi-tat-sv {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 8px;
      padding: 8px 12px;
      background: var(--color-muted);
      border: 1px solid var(--color-border);
      border-radius: 8px;
      margin-bottom: 12px;
    }
    .nhan-lt {
      font-size: 12px;
      font-weight: 600;
      color: var(--color-secondary-foreground);
    }
    .goi-y-chuyen-tab {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: 10px;
      margin-top: 14px;
    }
    .phu {
      color: var(--color-muted-foreground);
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
    .thong-tin-de-tai-ho-so {
      display: flex;
      flex-wrap: wrap;
      gap: 6px 20px;
      padding: 10px 12px;
      border-radius: 8px;
      background: var(--utc2-gold-cream, #fcf9e3);
      border: 1px solid #dfd390;
      margin-bottom: 10px;
      font-size: 13.5px;
    }
    .thong-ke-luoi {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
      gap: 12px;
      margin-bottom: 16px;
    }
    .o-thong-ke {
      padding: 12px 14px;
      background: var(--utc2-gold-cream, #fcf9e3);
      border: 1px solid #dfd390;
      border-radius: 8px;
      display: flex;
      flex-direction: column;
      gap: 4px;
    }
    .nhan-tk {
      font-size: 12px;
      font-weight: 600;
      color: var(--color-muted-foreground);
    }
    .gia-tri-tk {
      font-size: 17px;
      font-weight: 700;
      color: var(--color-foreground);
    }
    .gia-tri-tk.canh-bao {
      color: var(--color-destructive);
    }
    .phu-tk {
      font-size: 12px;
      color: var(--color-muted-foreground);
    }
    .xet-dk-luoi {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(320px, 1fr));
      gap: 16px;
    }
    .khung-dk {
      padding: 14px 16px;
      border: 1px solid var(--color-border);
      border-radius: 8px;
      background: #fff;
    }
    .khung-dk-dau {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      flex-wrap: wrap;
      margin-bottom: 6px;
    }
    .khung-dk-dau h4 {
      margin: 0;
    }
    .tom-tat-dk {
      margin: 4px 0 10px;
      font-size: 13px;
      color: var(--color-secondary-foreground);
    }
    .ds-luat {
      list-style: none;
      padding: 0;
      margin: 0;
      display: grid;
      gap: 8px;
    }
    .ds-luat li {
      padding: 8px 10px;
      background: var(--color-background);
      border-radius: 6px;
      border: 1px solid var(--color-border);
    }
    .dong-luat {
      display: flex;
      justify-content: space-between;
      align-items: center;
      gap: 8px;
    }
    .ly-do-luat {
      font-size: 12.5px;
      color: var(--color-muted-foreground);
      margin-top: 2px;
    }
    .chua-tl-wrap {
      margin-top: 12px;
    }
    .bang-nho {
      width: 100%;
      border-collapse: collapse;
      margin-top: 8px;
      font-size: 12.5px;
    }
    .bang-nho th,
    .bang-nho td {
      padding: 7px 10px;
      border: 1px solid var(--color-border);
      text-align: left;
    }
    .bang-nho th {
      background: var(--utc2-gold-cream, #fcf9e3);
      font-weight: 700;
    }
    .bang-nho tr.loai-tru {
      opacity: 0.6;
    }
    /* Bảng điểm học phần chuẩn XemBangDiem UTC2 (dải học kỳ Vàng #F5D033 + tiêu đề Kem #FCF9E3) */
    .khoi-hoc-ky {
      margin-bottom: 20px;
    }
    .khoi-hoc-ky:last-child {
      margin-bottom: 0;
    }
    .tieu-de-hk {
      padding: 8px 14px;
      border-radius: 6px 6px 0 0;
      background: var(--utc2-gold, #f5d033);
      border: 1px solid #d8b824;
      border-bottom: none;
      font-family: var(--font-heading);
      font-size: 13.5px;
      font-weight: 800;
      color: #111827;
      letter-spacing: 0.01em;
    }
    .bang-cuon {
      overflow-x: auto;
      border-radius: 0 0 6px 6px;
      border: 1px solid #d8dde3;
    }
    .bang-diem-gtvt {
      width: 100%;
      border-collapse: collapse;
      font-size: 13.5px;
    }
    .bang-diem-gtvt thead tr {
      background: var(--utc2-gold-cream, #fcf9e3);
      color: #111827;
    }
    .bang-diem-gtvt th {
      padding: 10px 14px;
      font-weight: 700;
      text-align: left;
      white-space: nowrap;
      border-bottom: 1.5px solid #d8d1ae;
      border-right: 1px solid #ebe6c9;
    }
    .bang-diem-gtvt th:last-child {
      border-right: none;
    }
    .bang-diem-gtvt td {
      padding: 10px 14px;
      border-bottom: 1px solid #e8ecf0;
      border-right: 1px solid #f1f4f8;
    }
    .bang-diem-gtvt td:last-child {
      border-right: none;
    }
    .bang-diem-gtvt tbody tr:hover {
      background: #fffdf0;
    }
    .bang-diem-gtvt .cot-stt {
      width: 56px;
      text-align: center;
    }
    .bang-diem-gtvt .cot-so {
      width: 92px;
      text-align: center;
    }
    .bang-diem-gtvt .cot-tt {
      width: 110px;
      text-align: center;
    }
    .ghi-chu-mon {
      margin-left: 6px;
      font-size: 12px;
      color: var(--color-muted-foreground);
    }
    .dong-tong td {
      background: var(--utc2-gold-cream, #fcf9e3);
      border-top: 1.5px solid #d8d1ae;
      border-bottom: none;
    }
  `,
})
export class KetQuaXetGiaoPage implements OnInit {
  private readonly api = inject(HoSoCuaToiService);
  private readonly donTuApi = inject(DonTuTongQuatService, { optional: true });
  private readonly phucKhaoApi = inject(PhucKhaoService, { optional: true });
  private readonly route = inject(ActivatedRoute, { optional: true });
  private readonly message = inject(NzMessageService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly trangThaiDon = nhanTrangThaiDon;
  protected readonly tabDangXem = signal<TabHoSoSv>('ho-so');
  protected readonly hoSo = signal<HoSoCuaToiXetGiaoItem[]>([]);
  protected readonly bangDiem = signal<BangDiemVaDieuKienCuaToiItem | null>(null);
  protected readonly hienHocPhanChuaTichLuy = signal(false);
  protected readonly dangTai = signal(false);
  protected readonly dangKhieuNai = signal<HoSoCuaToiXetGiaoItem | null>(null);
  protected readonly dangTamDung = signal<HoSoCuaToiXetGiaoItem | null>(null);
  protected readonly dangPhucKhao = signal<HoSoCuaToiXetGiaoItem | null>(null);
  protected readonly lamLai = signal<HoSoCuaToiXetGiaoItem | null>(null);
  protected readonly noiDung = signal('');
  protected readonly noiDungTamDung = signal('');
  protected readonly noiDungPhucKhao = signal('');
  protected readonly dangGui = signal(false);
  /** Dòng thời gian đã tải theo svTrongDotId (tải một lần, bật/tắt để xem). */
  protected readonly dongThoiGian = signal<Record<number, HoSoCuaToiDongThoiGianItem>>({});
  protected readonly dangMoDongThoiGian = signal<Record<number, boolean>>({});

  constructor() {
    this.tai();
  }

  ngOnInit(): void {
    this.route?.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      const t = params.get('tab');
      if (t === 'ho-so' || t === 'dieu-kien' || t === 'bang-diem') {
        this.tabDangXem.set(t);
      }
    });
  }

  protected chonTab(tab: TabHoSoSv): void {
    this.tabDangXem.set(tab);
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

  protected moTamDung(h: HoSoCuaToiXetGiaoItem): void {
    this.noiDungTamDung.set('');
    this.dangTamDung.set(h);
  }

  protected moPhucKhao(h: HoSoCuaToiXetGiaoItem): void {
    this.noiDungPhucKhao.set('');
    this.dangPhucKhao.set(h);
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

  protected guiTamDung(): void {
    const h = this.dangTamDung();
    if (!h || !this.donTuApi) {
      return;
    }
    this.dangGui.set(true);
    this.donTuApi
      .donTuTongQuatTao({
        id: h.svTrongDotId,
        body: { loaiDon: 'TamDung', noiDung: this.noiDungTamDung().trim() },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangGui.set(false);
          this.dangTamDung.set(null);
          this.message.success('Đã gửi đơn xin tạm dừng ĐATN cho Phòng Đào tạo.');
          this.tai();
        },
        error: () => this.dangGui.set(false),
      });
  }

  protected guiPhucKhao(): void {
    const h = this.dangPhucKhao();
    if (!h || !this.phucKhaoApi) {
      return;
    }
    this.dangGui.set(true);
    this.phucKhaoApi
      .phucKhaoTao({
        svTrongDotId: h.svTrongDotId,
        body: { noiDung: this.noiDungPhucKhao().trim() },
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.dangGui.set(false);
          this.dangPhucKhao.set(null);
          this.message.success('Đã gửi đơn phúc khảo điểm cho Phòng Đào tạo.');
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

    this.api
      .hoSoCuaToiBangDiem?.()
      ?.pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (bd) => this.bangDiem.set(bd),
        error: () => {
          // Không chặn hiển thị danh sách hồ sơ nếu tải bảng điểm lỗi.
        },
      });
  }
}
