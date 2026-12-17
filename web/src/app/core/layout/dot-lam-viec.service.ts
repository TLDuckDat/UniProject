import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { catchError, of } from 'rxjs';

import type { DotTomTat } from '../../api/models/dot-tom-tat';
import { DeTaiService } from '../../api/services/de-tai.service';
import { AuthService } from '../auth/auth.service';

const STORAGE_PREFIX = 'upm.dotLamViec.';

/**
 * Quản lý ngữ cảnh «Đợt ĐATN đang làm việc» thống nhất trên toàn ứng dụng
 * (Header, Trang chủ, Đề tài & phân công, Tiến độ 3 mốc, Nộp & đọc quyển).
 *
 * Khắc phục lỗi chọn nhầm đợt làm lại ở học kỳ tương lai (chưa bắt đầu / chưa có hồ sơ)
 * khiến sinh viên bị báo «chưa có hồ sơ» và giảng viên/Trưởng BM thấy bộ đếm bằng 0.
 */
@Injectable({ providedIn: 'root' })
export class DotLamViecService {
  private readonly deTaiApi = inject(DeTaiService, { optional: true });
  private readonly auth = inject(AuthService, { optional: true });

  readonly dots = signal<DotTomTat[]>([]);
  readonly dotId = signal<number | null>(null);
  readonly dangTai = signal(false);

  readonly dotDangChon = computed<DotTomTat | null>(() => {
    const id = this.dotId();
    if (id == null) return null;
    return this.dots().find((d) => d.id === id) ?? null;
  });

  private daNapKey: string | null = null;

  constructor() {
    effect(() => {
      const nd = typeof this.auth?.nguoiDung === 'function' ? this.auth.nguoiDung() : null;
      const cs =
        typeof this.auth?.coSoDangLamViec === 'function' ? this.auth.coSoDangLamViec() : null;
      const qSize = typeof this.auth?.quyen === 'function' ? this.auth.quyen().size : 0;
      const key = nd ? `${nd.id ?? nd.tenDangNhap}:${cs?.id ?? 0}:${qSize}` : null;
      untracked(() => {
        if (!key) {
          this.daNapKey = null;
          this.dots.set([]);
          this.dotId.set(null);
          return;
        }
        if (this.daNapKey !== key) {
          this.daNapKey = key;
          this.napDanhSachDot();
        }
      });
    });
  }

  /** Chọn đợt làm việc và ghi nhớ theo tài khoản hiện tại trong phiên trình duyệt. */
  chonDot(id: number | null): void {
    if (id == null) {
      this.dotId.set(null);
      return;
    }
    this.dotId.set(id);
    this.luuStorage(id);
  }

  /** Đảm bảo danh sách đợt đã tải; nếu có `uuTienDotId` (ví dụ từ query `?dotId=`) thì ưu tiên áp dụng. */
  damBaoTai(uuTienDotId?: number | null): void {
    if (uuTienDotId != null && Number.isFinite(uuTienDotId)) {
      const coTrongDs = this.dots().some((d) => d.id === uuTienDotId);
      if (coTrongDs || this.dots().length === 0) {
        this.chonDot(uuTienDotId);
      }
    }
    if (this.dots().length === 0 && !this.dangTai()) {
      this.napDanhSachDot(uuTienDotId);
    }
  }

  /** Tải lại danh sách đợt từ máy chủ. */
  lamMoi(uuTienDotId?: number | null): void {
    this.napDanhSachDot(uuTienDotId);
  }

  private napDanhSachDot(uuTienDotId?: number | null): void {
    if (!this.deTaiApi) return;
    this.dangTai.set(true);
    this.deTaiApi
      .deTaiDanhSachDot()
      .pipe(catchError(() => of([] as DotTomTat[])))
      .subscribe((ds) => {
        this.dots.set(ds);
        this.dangTai.set(false);
        const chon = this.xacDinhDotPhuHop(ds, uuTienDotId ?? this.dotId());
        this.dotId.set(chon);
        if (chon != null) {
          this.luuStorage(chon);
        }
      });
  }

  private xacDinhDotPhuHop(ds: DotTomTat[], uuTienId?: number | null): number | null {
    if (ds.length === 0) return null;

    if (uuTienId != null && ds.some((d) => d.id === uuTienId)) {
      return uuTienId;
    }

    const daLuu = this.docStorage();
    if (daLuu != null && ds.some((d) => d.id === daLuu)) {
      return daLuu;
    }

    return chonDotThongMinh(ds)?.id ?? null;
  }

  private storageKey(): string {
    const nd = typeof this.auth?.nguoiDung === 'function' ? this.auth.nguoiDung() : null;
    const userPart = nd?.id ?? nd?.tenDangNhap ?? 'anon';
    return `${STORAGE_PREFIX}${userPart}`;
  }

  private docStorage(): number | null {
    try {
      const raw = sessionStorage.getItem(this.storageKey());
      if (!raw) return null;
      const n = Number(raw);
      return Number.isFinite(n) ? n : null;
    } catch {
      return null;
    }
  }

  private luuStorage(id: number): void {
    try {
      sessionStorage.setItem(this.storageKey(), String(id));
    } catch {
      // Bỏ qua nếu môi trường chặn sessionStorage.
    }
  }
}

/**
 * Chọn đợt mặc định thông minh:
 * 1. Đợt chưa đóng có hồ sơ (`soHoSo > 0`) và đã bắt đầu (`ngayBatDau <= hôm nay`).
 * 2. Đợt chưa đóng có hồ sơ (`soHoSo > 0`).
 * 3. Đợt chưa đóng đã bắt đầu (`ngayBatDau <= hôm nay`).
 * 4. Đợt chưa đóng đầu tiên, hoặc đợt đầu tiên trong danh sách.
 */
export function chonDotThongMinh(
  ds: readonly DotTomTat[],
  homNayIso: string = layNgayHomNayIso(),
): DotTomTat | null {
  if (ds.length === 0) return null;
  const dangMo = ds.filter((d) => d.trangThai !== 'Dong');
  const nguon = dangMo.length > 0 ? dangMo : ds;

  const daBatDauVaCoHoSo = nguon.find(
    (d) => (d.soHoSo ?? 0) > 0 && (!d.ngayBatDau || d.ngayBatDau <= homNayIso),
  );
  if (daBatDauVaCoHoSo) return daBatDauVaCoHoSo;

  const coHoSo = nguon.find((d) => (d.soHoSo ?? 0) > 0);
  if (coHoSo) return coHoSo;

  const daBatDau = nguon.find((d) => !d.ngayBatDau || d.ngayBatDau <= homNayIso);
  if (daBatDau) return daBatDau;

  return nguon[0] ?? ds[0] ?? null;
}

function layNgayHomNayIso(): string {
  const now = new Date();
  const y = now.getFullYear();
  const m = String(now.getMonth() + 1).padStart(2, '0');
  const d = String(now.getDate()).padStart(2, '0');
  return `${y}-${m}-${d}`;
}
