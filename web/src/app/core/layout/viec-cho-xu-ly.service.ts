import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { catchError, of } from 'rxjs';

import type { BanCuoiChoTiepNhanItem } from '../../api/models/ban-cuoi-cho-tiep-nhan-item';
import type { DeTaiItem } from '../../api/models/de-tai-item';
import type { GvddTreHanItem } from '../../api/models/gvdd-tre-han-item';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { HoSoTienDoItem } from '../../api/models/ho-so-tien-do-item';
import type { QuyenCanDocItem } from '../../api/models/quyen-can-doc-item';
import { DeTaiService } from '../../api/services/de-tai.service';
import { DonTuTongQuatService } from '../../api/services/don-tu-tong-quat.service';
import { HoSoCuaToiService } from '../../api/services/ho-so-cua-toi.service';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { TienDoService } from '../../api/services/tien-do.service';
import { AuthService } from '../auth/auth.service';
import { DotLamViecService } from './dot-lam-viec.service';

/**
 * Trung tâm tổng hợp số lượng «Việc cần xác nhận / xử lý» theo vai trò và Đợt làm việc hiện tại.
 * Dùng chung cho:
 * - Huy hiệu (badge) đếm việc trên menu thanh bên (`MainLayout`)
 * - Bảng «Việc cần xác nhận ngay» trên `HomePage`
 * - Huy hiệu trên các Tab của `Đề tài`, `Tiến độ`, `Quyển`.
 */
@Injectable({ providedIn: 'root' })
export class ViecChoXuLyService {
  private readonly auth = inject(AuthService, { optional: true });
  private readonly dotLamViec = inject(DotLamViecService);
  private readonly deTaiApi = inject(DeTaiService, { optional: true });
  private readonly tienDoApi = inject(TienDoService, { optional: true });
  private readonly quyenApi = inject(QuyenDocDuyetService, { optional: true });
  private readonly hoSoApi = inject(HoSoCuaToiService, { optional: true });
  private readonly donTuApi = inject(DonTuTongQuatService, { optional: true });

  readonly gvDeTai = signal<DeTaiItem[]>([]);
  readonly gvTienDo = signal<HoSoTienDoItem[]>([]);
  readonly gvQuyenCanDoc = signal<QuyenCanDocItem[]>([]);
  readonly gvBanCuoiCho = signal<BanCuoiChoTiepNhanItem[]>([]);

  readonly bmDeTaiChoDuyet = signal<number>(0);
  readonly bmChuaCoGvhd = signal<number>(0);
  readonly bmDonDieuChinhCho = signal<number>(0);
  readonly bmGvddTreHan = signal<GvddTreHanItem[]>([]);

  readonly svHoSo = signal<HoSoCuaToiXetGiaoItem[]>([]);
  readonly thuVienBanCuoi = signal<BanCuoiChoTiepNhanItem[]>([]);
  readonly soDonChoXuLy = signal<number>(0);

  /** Số đề tài do SV tự đề xuất đang chờ GV xác nhận nhận hướng dẫn. */
  readonly gvSvDeXuatCho = computed(
    () =>
      this.gvDeTai().filter((d) => d.nguonDeXuat === 'SV' && d.trangThaiDuyet === 'Nhap').length,
  );

  /** Tổng số lượt SV đăng ký nguyện vọng đang chờ GV duyệt trên các đề tài đã duyệt. */
  readonly gvSvDangKyCho = computed(() =>
    this.gvDeTai()
      .filter((d) => d.trangThaiDuyet === 'DaDuyet')
      .reduce((acc, d) => acc + (d.soSVChoDuyet ?? 0), 0),
  );

  /** Số SV hướng dẫn chưa được lập phiếu giao hoặc có đơn gia hạn chờ duyệt. */
  readonly gvTienDoCanXuLy = computed(
    () => this.gvTienDo().filter((h) => !h.coPhieu || h.coDonDangCho).length,
  );

  /** Tổng số việc chờ xác nhận trên từng đường dẫn menu chính. */
  readonly badgeMenu = computed<Record<string, number>>(() => {
    const deTai =
      this.gvSvDeXuatCho() +
      this.gvSvDangKyCho() +
      this.bmDeTaiChoDuyet() +
      this.bmChuaCoGvhd() +
      this.bmDonDieuChinhCho();

    const tienDo = this.gvTienDoCanXuLy();
    const quyen =
      this.gvQuyenCanDoc().length + this.gvBanCuoiCho().length + this.bmGvddTreHan().length;
    const pdt = this.soDonChoXuLy();
    const thuVien = this.thuVienBanCuoi().filter((x) => x.gvhdDongY).length;

    return {
      '/de-tai': deTai,
      '/tien-do': tienDo,
      '/quyen': quyen,
      '/quan-ly-pdt': pdt,
      '/thu-vien': thuVien,
    };
  });

  readonly tongViecCanXuLy = computed(() =>
    Object.values(this.badgeMenu()).reduce((a, b) => a + b, 0),
  );

  constructor() {
    effect(() => {
      if (typeof this.auth?.nguoiDung === 'function') this.auth.nguoiDung();
      if (typeof this.auth?.quyen === 'function') this.auth.quyen();
      const dotId = this.dotLamViec.dotId();
      untracked(() => {
        this.nap(dotId);
      });
    });
  }

  /** Làm mới lại số liệu sau khi người dùng vừa duyệt / xác nhận một mục. */
  lamMoi(): void {
    this.nap(this.dotLamViec.dotId());
  }

  private coVaiTro(...v: string[]): boolean {
    return typeof this.auth?.coVaiTro === 'function' ? this.auth.coVaiTro(...v) : false;
  }

  private coQuyen(...q: string[]): boolean {
    return typeof this.auth?.coQuyen === 'function' ? this.auth.coQuyen(...q) : false;
  }

  private nap(dotId: number | null): void {
    const laGv = this.coVaiTro('GiangVien', 'GVHD', 'GVDD', 'ThanhVienHoiDong');
    const laTbm = this.coQuyen('PhanCong.QuanLy');
    const laSv = this.coQuyen('HoSo.CuaToi');
    const laThuVien = this.coQuyen('ThuVien.TiepNhan');
    const laPdt = this.coQuyen('Dot.QuanLy');

    if (!laSv) this.svHoSo.set([]);
    if (!laThuVien) this.thuVienBanCuoi.set([]);
    if (!laPdt) this.soDonChoXuLy.set(0);
    if (!laGv) {
      this.gvDeTai.set([]);
      this.gvTienDo.set([]);
      this.gvQuyenCanDoc.set([]);
      this.gvBanCuoiCho.set([]);
    }
    if (!laTbm) {
      this.bmDeTaiChoDuyet.set(0);
      this.bmChuaCoGvhd.set(0);
      this.bmDonDieuChinhCho.set(0);
      this.bmGvddTreHan.set([]);
    }

    if (laSv && this.hoSoApi) {
      this.hoSoApi
        .hoSoCuaToiXetGiao()
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.svHoSo.set(ds));
    }

    if (laThuVien && this.quyenApi) {
      this.quyenApi
        .quyenBanCuoiChoTiepNhan()
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.thuVienBanCuoi.set(ds));
    }

    if (laPdt && this.donTuApi) {
      this.donTuApi
        .donTuTongQuatChoXuLy()
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.soDonChoXuLy.set(ds.length));
    }

    if (!dotId) return;

    if (laGv) {
      this.deTaiApi
        ?.deTaiCuaToi({ dotId })
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.gvDeTai.set(ds));

      this.tienDoApi
        ?.tienDoGvDanhSach({ dotId })
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.gvTienDo.set(ds));

      this.quyenApi
        ?.quyenCanDoc({ dotId })
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.gvQuyenCanDoc.set(ds));

      this.quyenApi
        ?.quyenBanCuoiChoGvhd({ dotId })
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.gvBanCuoiCho.set(ds));
    }

    if (laTbm) {
      this.deTaiApi
        ?.deTaiDanhSach({ dotId })
        .pipe(catchError(() => of([])))
        .subscribe((ds) =>
          this.bmDeTaiChoDuyet.set(ds.filter((d) => d.trangThaiDuyet === 'ChoDuyet').length),
        );

      this.deTaiApi
        ?.deTaiPhanCongDot({ dotId })
        .pipe(catchError(() => of({ hoSo: [], tai: [] })))
        .subscribe((res) => this.bmChuaCoGvhd.set(res.hoSo.filter((h) => !h.gvhd).length));

      this.deTaiApi
        ?.deTaiDonDieuChinhDanhSach({ dotId })
        .pipe(catchError(() => of([])))
        .subscribe((ds) =>
          this.bmDonDieuChinhCho.set(ds.filter((x) => x.trangThai === 'ChoXuLy').length),
        );

      this.quyenApi
        ?.quyenGvddTreHan({ dotId })
        .pipe(catchError(() => of([])))
        .subscribe((ds) => this.bmGvddTreHan.set(ds));
    }
  }
}
