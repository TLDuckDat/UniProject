import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed, toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { PingResponse } from '../../api/models';
import type { BanCuoiChoTiepNhanItem } from '../../api/models/ban-cuoi-cho-tiep-nhan-item';
import type { DeTaiItem } from '../../api/models/de-tai-item';
import type { DotTomTat } from '../../api/models/dot-tom-tat';
import type { GvddTreHanItem } from '../../api/models/gvdd-tre-han-item';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { HoSoTienDoItem } from '../../api/models/ho-so-tien-do-item';
import type { QuyenCanDocItem } from '../../api/models/quyen-can-doc-item';
import { SystemService } from '../../api/services';
import { DeTaiService } from '../../api/services/de-tai.service';
import { DonTuTongQuatService } from '../../api/services/don-tu-tong-quat.service';
import { HoSoCuaToiService } from '../../api/services/ho-so-cua-toi.service';
import { QuyenDocDuyetService } from '../../api/services/quyen-doc-duyet.service';
import { TienDoService } from '../../api/services/tien-do.service';
import { AuthService } from '../../core/auth/auth.service';
import { taoMenu } from '../../core/layout/menu';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { TrangThaiTagComponent } from '../../shared/components/trang-thai-tag/trang-thai-tag.component';
import { HuongDanNoteComponent } from '../../shared/huong-dan/huong-dan-note.component';

type PingState = { status: 'loading' } | { status: 'ok'; data: PingResponse } | { status: 'error' };

export interface TheViecVaiTro {
  nhom: string;
  nhan: string;
  moTa: string;
  duongDan: string;
  icon: string;
  soLuong?: number;
  mauTag?: string;
  nhanTag?: string;
}

/**
 * Trang chủ: lời chào theo người dùng và vai trò, bảng việc cần xử lý / truy cập nhanh chuyên biệt theo từng vai trò,
 * lối tắt tới các khu chức năng (lấy từ menu đã lọc theo quyền – đúng cả khi Quản trị đang đóng vai),
 * và một dòng trạng thái máy chủ (GET /api/v1/ping).
 */
@Component({
  selector: 'app-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    RouterLink,
    NzButtonModule,
    NzTagModule,
    HuongDanNoteComponent,
    SvgIconComponent,
    TrangThaiTagComponent,
  ],
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  private readonly system = inject(SystemService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);

  private readonly deTaiApi = inject(DeTaiService, { optional: true });
  private readonly tienDoApi = inject(TienDoService, { optional: true });
  private readonly quyenApi = inject(QuyenDocDuyetService, { optional: true });
  private readonly hoSoApi = inject(HoSoCuaToiService, { optional: true });
  private readonly donTuApi = inject(DonTuTongQuatService, { optional: true });

  private readonly reloadCount = signal(0);

  protected readonly dotHienHanh = signal<DotTomTat | null>(null);
  protected readonly gvDeTai = signal<DeTaiItem[]>([]);
  protected readonly gvTienDo = signal<HoSoTienDoItem[]>([]);
  protected readonly gvQuyenCanDoc = signal<QuyenCanDocItem[]>([]);
  protected readonly gvBanCuoiCho = signal<BanCuoiChoTiepNhanItem[]>([]);
  protected readonly bmDeTaiChoDuyet = signal<number>(0);
  protected readonly bmChuaCoGvhd = signal<number>(0);
  protected readonly bmGvddTreHan = signal<GvddTreHanItem[]>([]);
  protected readonly svHoSo = signal<HoSoCuaToiXetGiaoItem[]>([]);
  protected readonly thuVienBanCuoi = signal<BanCuoiChoTiepNhanItem[]>([]);
  protected readonly soDonChoXuLy = signal<number>(0);

  protected readonly ten = computed(() => {
    const nd = this.auth.nguoiDung();
    return nd?.hoTen || nd?.tenDangNhap || '';
  });

  protected readonly vaiTro = computed(() => [
    ...new Set((this.auth.nguoiDung()?.vaiTro ?? []).map((v) => v.tenVaiTro)),
  ]);

  /** Lối tắt = các mục menu (trừ Trang chủ) của route layout, lọc theo quyền hiện tại. */
  protected readonly loiTat = computed(() => {
    this.auth.quyen();
    this.auth.nguoiDung();
    const layout = this.router.config.find((r) => r.path === '' && r.children?.length);
    return taoMenu(
      layout?.children,
      (...q) => this.auth.coQuyen(...q),
      (...v) => this.auth.coVaiTro(...v),
    ).filter((m) => m.duongDan !== '/');
  });

  /** Các thẻ công việc & lối tắt thao tác nhanh được cá nhân hóa theo từng vai trò của người dùng. */
  protected readonly theCongViec = computed<TheViecVaiTro[]>(() => {
    this.auth.quyen();
    this.auth.nguoiDung();
    const ds: TheViecVaiTro[] = [];

    const laGv = this.auth.coVaiTro('GiangVien', 'GVHD', 'GVDD', 'ThanhVienHoiDong');
    const laTbm = this.auth.coQuyen('PhanCong.QuanLy');
    const laPdt = this.auth.coQuyen('Dot.QuanLy');
    const laThuVien = this.auth.coQuyen('ThuVien.TiepNhan');
    const laGiaoVuKhoa = this.auth.coVaiTro('GiaoVu', 'LanhDaoKhoa');
    const laQuanTri = this.auth.coQuyen('TaiKhoan.QuanLy');
    const laSv = this.auth.coQuyen('HoSo.CuaToi');

    if (laSv) {
      ds.push(
        {
          nhom: 'Sinh viên',
          nhan: 'Bảng điểm & Tự kiểm tra điều kiện ĐATN',
          moTa: 'Tra cứu điểm các môn học theo từng học kỳ, GPA tích lũy và xét điều kiện làm / bảo vệ ĐATN',
          duongDan: '/ho-so',
          icon: 'ho-so',
          mauTag: 'blue',
          nhanTag: 'Xem điểm & Xét điều kiện',
        },
        {
          nhom: 'Sinh viên',
          nhan: 'Đề tài & Đăng ký nguyện vọng GVHD',
          moTa: 'Xem danh sách đề tài ĐATN trong đợt hoặc tự đề xuất đề tài mới với giảng viên hướng dẫn',
          duongDan: '/de-tai',
          icon: 'de-tai',
        },
      );
    }

    if (laGv) {
      const svDeXuatCho = this.gvDeTai().filter(
        (d) => d.nguonDeXuat === 'SV' && d.trangThaiDuyet === 'Nhap',
      ).length;
      const dangQuanLy = this.gvDeTai().filter((d) => d.trangThaiDuyet === 'DaDuyet').length;
      const svHuongDan = this.gvTienDo().length;
      const quyenDoc = this.gvQuyenCanDoc().length;
      const banCuoi = this.gvBanCuoiCho().length;

      ds.push(
        {
          nhom: 'Giảng viên',
          nhan: 'Sinh viên đề xuất đề tài',
          moTa: 'Xem đề tài do SV tự đề xuất, xác nhận nhận hướng dẫn hoặc từ chối',
          duongDan: '/de-tai',
          icon: 'sv-de-xuat',
          soLuong: svDeXuatCho,
          mauTag: svDeXuatCho > 0 ? 'orange' : 'default',
          nhanTag: svDeXuatCho > 0 ? `${svDeXuatCho} chờ xác nhận` : 'Đã xử lý hết',
        },
        {
          nhom: 'Giảng viên',
          nhan: 'Đề tài đang quản lý',
          moTa: 'Đề xuất đề tài mới và duyệt sinh viên đăng ký nguyện vọng vào đề tài đã duyệt',
          duongDan: '/de-tai',
          icon: 'de-tai-quan-ly',
          soLuong: dangQuanLy,
          mauTag: 'blue',
          nhanTag: `${dangQuanLy} đề tài đã duyệt`,
        },
        {
          nhom: 'Giảng viên hướng dẫn',
          nhan: 'Sinh viên đang hướng dẫn & Phiếu giao NV',
          moTa: 'Lập phiếu giao nhiệm vụ PDF, chấm nhận xét 3 mốc tiến độ và duyệt đơn gia hạn',
          duongDan: '/tien-do',
          icon: 'phieu-giao-nv',
          soLuong: svHuongDan,
          mauTag: 'cyan',
          nhanTag: `${svHuongDan} sinh viên`,
        },
        {
          nhom: 'GVHD & GV đọc duyệt',
          nhan: 'Đọc duyệt quyển & Xác nhận bản cuối',
          moTa: 'Ghi ý kiến GVHD, chấm điểm đọc duyệt GVĐD và xác nhận bản cuối trước khi lưu trữ',
          duongDan: '/quyen',
          icon: 'doc-duyet-quyen',
          soLuong: quyenDoc + banCuoi,
          mauTag: quyenDoc + banCuoi > 0 ? 'gold' : 'default',
          nhanTag: `${quyenDoc} quyển · ${banCuoi} bản cuối`,
        },
        {
          nhom: 'Hội đồng bảo vệ',
          nhan: 'Hội đồng & Chấm điểm bảo vệ',
          moTa: 'Xem lịch các hội đồng tham gia và nhập phiếu điểm thành viên hội đồng',
          duongDan: '/hoi-dong',
          icon: 'cham-diem-hd',
        },
      );
    }

    if (laTbm) {
      const choDuyet = this.bmDeTaiChoDuyet();
      const chuaGvhd = this.bmChuaCoGvhd();
      const treHan = this.bmGvddTreHan().length;

      ds.push(
        {
          nhom: 'Trưởng Bộ môn',
          nhan: 'Duyệt đề tài & Phân công GVHD / GVĐD',
          moTa: 'Duyệt đề tài mới, theo dõi tải giảng viên và gán GVHD/GVĐD cho sinh viên',
          duongDan: '/de-tai',
          icon: 'phan-cong-bm',
          soLuong: choDuyet + chuaGvhd,
          mauTag: choDuyet + chuaGvhd > 0 ? 'orange' : 'green',
          nhanTag: `${choDuyet} đề tài chờ · ${chuaGvhd} SV chưa có GVHD`,
        },
        {
          nhom: 'Trưởng Bộ môn',
          nhan: 'Giám sát tiến độ Bộ môn & Đơn xin dừng',
          moTa: 'Theo dõi sinh viên trễ mốc tiến độ trong bộ môn và xử lý đơn xin dừng ĐATN',
          duongDan: '/tien-do',
          icon: 'giam-sat-bm',
        },
        {
          nhom: 'Trưởng Bộ môn',
          nhan: 'GVĐD quá hạn & Kiểm tra đạo văn / Bản bảo vệ',
          moTa: 'Thay GVĐD quá hạn, nhập đạo văn thủ công và đánh dấu bản bảo vệ',
          duongDan: '/quyen',
          icon: 'kiem-tra-dao-van',
          soLuong: treHan,
          mauTag: treHan > 0 ? 'red' : 'default',
          nhanTag: treHan > 0 ? `${treHan} GVĐD trễ hạn` : 'Không có trễ hạn',
        },
      );
    }

    if (laPdt) {
      const donCho = this.soDonChoXuLy();
      ds.push(
        {
          nhom: 'Phòng Đào tạo',
          nhan: 'Quản lý Đợt ĐATN & Xuất báo cáo',
          moTa: 'Tạo đợt, chạy xét điều kiện, lập hội đồng, xem thống kê và xuất báo cáo Excel',
          duongDan: '/dot-datn',
          icon: 'dot-datn',
        },
        {
          nhom: 'Phòng Đào tạo',
          nhan: 'Hộp đơn chờ xử lý',
          moTa: 'Duyệt đơn khiếu nại xét giao, đơn xin tạm dừng và đơn phúc khảo điểm',
          duongDan: '/quan-ly-pdt/hop-don',
          icon: 'hop-don',
          soLuong: donCho,
          mauTag: donCho > 0 ? 'orange' : 'default',
          nhanTag: donCho > 0 ? `${donCho} đơn chờ xử lý` : 'Không có đơn tồn',
        },
        {
          nhom: 'Phòng Đào tạo',
          nhan: 'Ban hành Quyết định & Ký số',
          moTa: 'Soạn thảo, trình ký, ký số PAdES và công bố các quyết định giao ĐATN / hội đồng',
          duongDan: '/quan-ly-pdt/quyet-dinh',
          icon: 'quyet-dinh',
        },
        {
          nhom: 'Phòng Đào tạo',
          nhan: 'Hồ sơ liêm chính học thuật',
          moTa: 'Theo dõi và ghi nhận biên bản xử lý các trường hợp vi phạm đạo văn / liêm chính',
          duongDan: '/quan-ly-pdt/liem-chinh',
          icon: 'liem-chinh',
        },
      );
    }

    if (laGiaoVuKhoa && !laPdt) {
      ds.push(
        {
          nhom: 'Khoa / Giáo vụ',
          nhan: 'Theo dõi Đợt ĐATN & Danh sách xét duyệt',
          moTa: 'Xem danh sách sinh viên trong đợt, kết quả xét điều kiện và xuất biểu mẫu',
          duongDan: '/dot-datn',
          icon: 'dot-datn',
        },
        {
          nhom: 'Khoa / Giáo vụ',
          nhan: 'Hội đồng & Phiên bảo vệ cấp Khoa',
          moTa: 'Quản lý hội đồng, xếp lịch phiên bảo vệ và theo dõi điểm bảo vệ của khoa',
          duongDan: '/hoi-dong',
          icon: 'hoi-dong',
        },
      );
    }

    if (laThuVien) {
      const choTiepNhan = this.thuVienBanCuoi().length;
      const duDk = this.thuVienBanCuoi().filter((x) => x.gvhdDongY).length;
      ds.push({
        nhom: 'Thư viện',
        nhan: 'Hàng đợi tiếp nhận & Lưu trữ bản cuối',
        moTa: 'Kiểm tra bản cuối đã được GVHD xác nhận và bấm Tiếp nhận để hoàn tất hồ sơ SV',
        duongDan: '/thu-vien',
        icon: 'thu-vien',
        soLuong: choTiepNhan,
        mauTag: duDk > 0 ? 'green' : 'default',
        nhanTag: `${duDk} đủ ĐK tiếp nhận / ${choTiepNhan} hồ sơ`,
      });
    }

    if (laQuanTri) {
      ds.push(
        {
          nhom: 'Quản trị hệ thống',
          nhan: 'Danh mục Cơ sở · Khoa · Bộ môn · Giảng viên',
          moTa: 'Quản trị cấu trúc đơn vị, giảng viên, chương trình đào tạo và học phần toàn trường',
          duongDan: '/quan-tri',
          icon: 'quan-tri',
        },
        {
          nhom: 'Quản trị hệ thống',
          nhan: 'RuleSet & Tham số xét điều kiện / bảo vệ',
          moTa: 'Thiết lập quy chế, ngưỡng GPA, số thành viên hội đồng, đạo văn và gán theo khóa học',
          duongDan: '/quan-tri/rule-set',
          icon: 'dot-datn',
        },
        {
          nhom: 'Quản trị hệ thống',
          nhan: 'Quản lý Tài khoản & Import đồng bộ QĐT',
          moTa: 'Tạo tài khoản nội bộ, gán vai trò theo phạm vi và nhập CSV sinh viên / bảng điểm',
          duongDan: '/quan-tri/tai-khoan',
          icon: 'tai-khoan',
        },
        {
          nhom: 'Quản trị hệ thống',
          nhan: 'Đổi vai (Impersonation) kiểm thử nghiệp vụ',
          moTa: 'Tạm đóng vai Phòng ĐT, Bộ môn, Giảng viên, Giáo vụ, Thư viện hoặc Sinh viên (Ctrl+K)',
          duongDan: '/quan-tri/chuyen-vai-tro',
          icon: 'doi-vai',
        },
      );
    }

    return ds;
  });

  /** Trạng thái gọi GET /api/v1/ping; gọi lại mỗi khi `reloadCount` thay đổi. */
  protected readonly ping = toSignal(
    toObservable(this.reloadCount).pipe(
      switchMap(() =>
        this.system.ping().pipe(
          map((data): PingState => ({ status: 'ok', data })),
          // Interceptor đã hiển thị nz-message; ở đây chỉ chuyển sang trạng thái lỗi.
          catchError(() => of<PingState>({ status: 'error' })),
          startWith<PingState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as PingState },
  );

  constructor() {
    effect(() => {
      this.auth.nguoiDung();
      this.auth.quyen();
      untracked(() => {
        this.napDuLieuVaiTro();
      });
    });
  }

  protected reload(): void {
    this.reloadCount.update((n) => n + 1);
    this.napDuLieuVaiTro();
  }

  private napDuLieuVaiTro(): void {
    const laGv = this.auth.coVaiTro('GiangVien', 'GVHD', 'GVDD', 'ThanhVienHoiDong');
    const laTbm = this.auth.coQuyen('PhanCong.QuanLy');
    const laSv = this.auth.coQuyen('HoSo.CuaToi');
    const laThuVien = this.auth.coQuyen('ThuVien.TiepNhan');
    const laPdt = this.auth.coQuyen('Dot.QuanLy');

    if (laSv && this.hoSoApi) {
      this.hoSoApi
        .hoSoCuaToiXetGiao()
        .pipe(
          catchError(() => of([])),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((ds) => this.svHoSo.set(ds));
    }

    if (laThuVien && this.quyenApi) {
      this.quyenApi
        .quyenBanCuoiChoTiepNhan()
        .pipe(
          catchError(() => of([])),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((ds) => this.thuVienBanCuoi.set(ds));
    }

    if (laPdt && this.donTuApi) {
      this.donTuApi
        .donTuTongQuatChoXuLy()
        .pipe(
          catchError(() => of([])),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((ds) => this.soDonChoXuLy.set(ds.length));
    }

    if ((laGv || laTbm) && this.deTaiApi) {
      this.deTaiApi
        .deTaiDanhSachDot()
        .pipe(
          catchError(() => of([] as DotTomTat[])),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe((dots: DotTomTat[]) => {
          const dot = dots.find((d) => d.trangThai !== 'Dong') ?? dots[0] ?? null;
          this.dotHienHanh.set(dot);
          if (!dot) return;

          if (laGv) {
            this.deTaiApi
              ?.deTaiCuaToi({ dotId: dot.id })
              .pipe(
                catchError(() => of([])),
                takeUntilDestroyed(this.destroyRef),
              )
              .subscribe((ds) => this.gvDeTai.set(ds));

            this.tienDoApi
              ?.tienDoGvDanhSach({ dotId: dot.id })
              .pipe(
                catchError(() => of([])),
                takeUntilDestroyed(this.destroyRef),
              )
              .subscribe((ds) => this.gvTienDo.set(ds));

            this.quyenApi
              ?.quyenCanDoc({ dotId: dot.id })
              .pipe(
                catchError(() => of([])),
                takeUntilDestroyed(this.destroyRef),
              )
              .subscribe((ds) => this.gvQuyenCanDoc.set(ds));

            this.quyenApi
              ?.quyenBanCuoiChoGvhd({ dotId: dot.id })
              .pipe(
                catchError(() => of([])),
                takeUntilDestroyed(this.destroyRef),
              )
              .subscribe((ds) => this.gvBanCuoiCho.set(ds));
          }

          if (laTbm) {
            this.deTaiApi
              ?.deTaiDanhSach({ dotId: dot.id })
              .pipe(
                catchError(() => of([])),
                takeUntilDestroyed(this.destroyRef),
              )
              .subscribe((ds) =>
                this.bmDeTaiChoDuyet.set(ds.filter((d) => d.trangThaiDuyet === 'ChoDuyet').length),
              );

            this.deTaiApi
              ?.deTaiPhanCongDot({ dotId: dot.id })
              .pipe(
                catchError(() => of({ hoSo: [], tai: [] })),
                takeUntilDestroyed(this.destroyRef),
              )
              .subscribe((res) => this.bmChuaCoGvhd.set(res.hoSo.filter((h) => !h.gvhd).length));

            this.quyenApi
              ?.quyenGvddTreHan({ dotId: dot.id })
              .pipe(
                catchError(() => of([])),
                takeUntilDestroyed(this.destroyRef),
              )
              .subscribe((ds) => this.bmGvddTreHan.set(ds));
          }
        });
    }
  }
}
