import { computed, inject, Injectable, signal } from '@angular/core';

import { AuthService } from '../../core/auth/auth.service';
import { ActorKey } from './huong-dan-du-lieu';

const PREFIX = 'upm.huongDan.';

/**
 * Quản lý trạng thái Bật/Tắt các ghi chú hướng dẫn trực tuyến trên từng màn hình
 * (lưu riêng theo tên đăng nhập trong localStorage, mặc định BẬT) và trạng thái ngăn kéo Sổ tay hướng dẫn.
 */
@Injectable({ providedIn: 'root' })
export class HuongDanService {
  private readonly auth = inject(AuthService, { optional: true });

  private readonly caiDatTheoUser = signal<Record<string, boolean>>({});
  readonly drawerMo = signal(false);
  readonly actorDangXem = signal<ActorKey>('QuanTri');

  /** Hiện tại tài khoản đang dùng có bật hướng dẫn ngữ cảnh hay không (mặc định true). */
  readonly hienHuongDan = computed(() => {
    const user = this.layTenDangNhap();
    const override = this.caiDatTheoUser()[user];
    if (override !== undefined) {
      return override;
    }
    return docTrangThai(user);
  });

  datHienHuongDan(bat: boolean): void {
    const user = this.layTenDangNhap();
    this.caiDatTheoUser.update((m) => ({ ...m, [user]: bat }));
    luuTrangThai(user, bat);
  }

  moSoTay(actor?: ActorKey): void {
    this.actorDangXem.set(actor ?? this.xacDinhActorMacDinh());
    this.drawerMo.set(true);
  }

  dongSoTay(): void {
    this.drawerMo.set(false);
  }

  xacDinhActorMacDinh(): ActorKey {
    const coVaiTro = (v: string) =>
      typeof this.auth?.coVaiTro === 'function' && this.auth.coVaiTro(v);
    if (coVaiTro('QuanTri')) return 'QuanTri';
    if (coVaiTro('PhongDaoTao')) return 'PhongDaoTao';
    if (coVaiTro('TruongBoMon')) return 'TruongBoMon';
    if (coVaiTro('LanhDaoKhoa')) return 'LanhDaoKhoa';
    if (coVaiTro('GiaoVu')) return 'GiaoVu';
    if (coVaiTro('ThuVien')) return 'ThuVien';
    if (coVaiTro('GiangVien')) return 'GiangVien';
    return 'SinhVien';
  }

  private layTenDangNhap(): string {
    return typeof this.auth?.nguoiDung === 'function'
      ? (this.auth.nguoiDung()?.tenDangNhap ?? '_macDinh')
      : '_macDinh';
  }
}

function docTrangThai(user: string): boolean {
  try {
    const raw = localStorage.getItem(PREFIX + user);
    return raw === null ? true : raw === '1';
  } catch {
    return true;
  }
}

function luuTrangThai(user: string, bat: boolean): void {
  try {
    localStorage.setItem(PREFIX + user, bat ? '1' : '0');
  } catch {
    // Trình duyệt chặn storage: vẫn giữ trạng thái trong phiên hiện tại.
  }
}
