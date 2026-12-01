import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzResultModule } from 'ng-zorro-antd/result';
import { NzTagModule } from 'ng-zorro-antd/tag';

import { AuthService } from '../../core/auth/auth.service';
import { Quyen } from '../../core/auth/quyen';

@Component({
  selector: 'app-forbidden-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NzAlertModule, NzButtonModule, NzResultModule, NzTagModule],
  template: `
    <nz-result nzStatus="403" nzTitle="403 – Không có quyền truy cập">
      <div nz-result-subtitle>
        <p>Trang này không nằm trong phạm vi quyền của tài khoản hiện tại.</p>
        @if (nd(); as u) {
          <div class="vai-tro-hien-tai">
            <span
              >Đang đăng nhập: <strong>{{ u.hoTen || u.tenDangNhap }}</strong></span
            >
            @for (v of tenVaiTros(); track v) {
              <nz-tag>{{ v }}</nz-tag>
            }
          </div>
        }
      </div>

      <div nz-result-content>
        @if (laQuanTri()) {
          <nz-alert
            nzType="info"
            nzShowIcon
            nzMessage="Lưu ý cho Quản trị hệ thống (admin)"
            nzDescription="Tài khoản Quản trị hệ thống chỉ quản lý Danh mục, RuleSet, Tài khoản & Phân quyền. Để xem và thao tác trực tiếp trên quy trình ĐATN (Phòng Đào tạo, Bộ môn, Giảng viên, Sinh viên…), hãy bấm «Đổi vai kiểm thử» (hoặc nhấn Ctrl+K ở thanh trên cùng)."
          />
        } @else {
          <nz-alert
            nzType="info"
            nzShowIcon
            nzMessage="Gợi ý điều hướng"
            nzDescription="Bạn có thể quay về Trang chủ hoặc chuyển đến đúng khu vực chức năng được cấp quyền bên dưới."
          />
        }
      </div>

      <div nz-result-extra class="nut-loi">
        <a nz-button nzType="primary" routerLink="/">Về trang chủ</a>
        @if (coQuanTri()) {
          <a nz-button routerLink="/quan-tri">Khu Quản trị hệ thống</a>
        }
        @if (coDoiVai()) {
          <a nz-button routerLink="/quan-tri/chuyen-vai-tro">Đổi vai kiểm thử</a>
        }
        @if (coDot()) {
          <a nz-button routerLink="/dot-datn">Đợt ĐATN & xét ĐK</a>
        }
        @if (coDeTai()) {
          <a nz-button routerLink="/de-tai">Đề tài & phân công</a>
        }
        @if (coHoSo()) {
          <a nz-button routerLink="/ho-so">Hồ sơ ĐATN của tôi</a>
        }
        @if (coThuVien()) {
          <a nz-button routerLink="/thu-vien">Tiếp nhận bản cuối</a>
        }
        <button nz-button type="button" (click)="quayLai()">Quay lại trang trước</button>
      </div>
    </nz-result>
  `,
  styles: `
    .vai-tro-hien-tai {
      display: inline-flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: center;
      gap: 6px;
      margin-top: 4px;
    }
    .nut-loi {
      display: flex;
      flex-wrap: wrap;
      justify-content: center;
      gap: 8px;
    }
  `,
})
export class ForbiddenPage {
  private readonly auth = inject(AuthService);

  protected readonly nd = this.auth.nguoiDung;
  protected readonly tenVaiTros = computed(() => [
    ...new Set((this.auth.nguoiDung()?.vaiTro ?? []).map((v) => v.tenVaiTro)),
  ]);
  protected readonly laQuanTri = computed(() => this.auth.coVaiTro('QuanTri'));
  protected readonly coQuanTri = computed(() =>
    this.auth.coQuyen(Quyen.TaiKhoanQuanLy, Quyen.RuleSetQuanLy, Quyen.DanhMucQuanLy),
  );
  protected readonly coDoiVai = computed(() => this.auth.coQuyen(Quyen.HeThongChuyenVaiTro));
  protected readonly coDot = computed(() =>
    this.auth.coQuyen(
      Quyen.DotQuanLy,
      Quyen.XetDieuKienChay,
      Quyen.LichBaoVeQuanLy,
      Quyen.HoiDongDeXuat,
    ),
  );
  protected readonly coDeTai = computed(() =>
    this.auth.coQuyen(Quyen.DeTaiDeXuat, Quyen.DeTaiDuyet, Quyen.PhanCongQuanLy),
  );
  protected readonly coHoSo = computed(() => this.auth.coQuyen(Quyen.HoSoCuaToi));
  protected readonly coThuVien = computed(() => this.auth.coQuyen(Quyen.ThuVienTiepNhan));

  protected quayLai(): void {
    if (typeof window !== 'undefined' && window.history.length > 1) {
      window.history.back();
    }
  }
}

@Component({
  selector: 'app-not-found-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NzButtonModule, NzResultModule],
  template: `
    <nz-result nzStatus="404" nzTitle="404" nzSubTitle="Không tìm thấy trang bạn yêu cầu.">
      <div nz-result-extra>
        <a nz-button nzType="primary" routerLink="/">Về trang chủ</a>
      </div>
    </nz-result>
  `,
})
export class NotFoundPage {}
