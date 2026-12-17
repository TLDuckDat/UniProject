import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { Params, Router, RouterLink } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzTagModule } from 'ng-zorro-antd/tag';
import { catchError, map, of, startWith, switchMap } from 'rxjs';

import { PingResponse } from '../../api/models';
import type { HoSoCuaToiXetGiaoItem } from '../../api/models/ho-so-cua-toi-xet-giao-item';
import type { TrangThaiSvTrongDot } from '../../api/models/trang-thai-sv-trong-dot';
import { SystemService } from '../../api/services';
import { AuthService } from '../../core/auth/auth.service';
import { DotLamViecService } from '../../core/layout/dot-lam-viec.service';
import { taoMenu } from '../../core/layout/menu';
import { ViecChoXuLyService } from '../../core/layout/viec-cho-xu-ly.service';
import { SvgIconComponent } from '../../shared/components/svg-icon/svg-icon.component';
import { TrangThaiTagComponent } from '../../shared/components/trang-thai-tag/trang-thai-tag.component';

type PingState = { status: 'loading' } | { status: 'ok'; data: PingResponse } | { status: 'error' };

export interface TheViecVaiTro {
  nhom: string;
  nhan: string;
  moTa: string;
  duongDan: string;
  queryParams?: Params;
  icon: string;
  soLuong?: number;
  mauTag?: string;
  nhanTag?: string;
  canXacNhan?: boolean;
  nhanNut?: string;
}

export interface BuocHanhTrinhSv {
  so: number;
  nhan: string;
  duongDan: string;
  trangThai: 'done' | 'current' | 'upcoming';
}

export interface GoiYBuocSv {
  tieuDe: string;
  moTa: string;
  nhanNut: string;
  duongDan: string;
}

/**
 * Trang chủ: lời chào theo người dùng và vai trò, Trung tâm «Việc cần xác nhận ngay» đưa thẳng tới đúng Tab/bộ lọc,
 * Thanh hành trình 6 bước ĐATN cho Sinh viên, bảng nghiệp vụ theo vai trò và lối tắt khu chức năng.
 */
@Component({
  selector: 'app-home-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, NzButtonModule, NzTagModule, SvgIconComponent, TrangThaiTagComponent],
  templateUrl: './home.page.html',
  styleUrl: './home.page.scss',
})
export class HomePage {
  private readonly system = inject(SystemService);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly dotLamViec = inject(DotLamViecService);
  protected readonly viecCho = inject(ViecChoXuLyService);

  private readonly reloadCount = signal(0);

  constructor() {
    this.dotLamViec.damBaoTai();
  }

  protected readonly dotHienHanh = computed(() => this.dotLamViec.dotDangChon());
  protected readonly svHoSo = computed(() => this.viecCho.svHoSo());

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
          nhan: 'Đề tài & Đăng ký nguyện vọng GVHD',
          moTa: 'Chọn nguyện vọng trực tiếp trên bảng đề tài mở hoặc tự đề xuất đề tài mới với giảng viên',
          duongDan: '/de-tai',
          queryParams: { tab: 'sv' },
          icon: 'de-tai',
          mauTag: 'blue',
          nhanTag: 'Đề xuất & Nguyện vọng',
        },
        {
          nhom: 'Sinh viên',
          nhan: 'Tự kiểm tra điều kiện ĐATN (G1–G3, K1–K6)',
          moTa: 'Đối chiếu tín chỉ tích lũy, GPA và các điều kiện nhận đề tài / bảo vệ theo quy chế khóa học',
          duongDan: '/ho-so',
          queryParams: { tab: 'dieu-kien' },
          icon: 'chay-xet',
          mauTag: 'gold',
          nhanTag: 'Xét điều kiện',
        },
        {
          nhom: 'Sinh viên',
          nhan: 'Bảng điểm học phần theo học kỳ',
          moTa: 'Tra cứu chi tiết điểm hệ 10, điểm chữ, hệ 4 và kết quả từng môn học toàn khóa',
          duongDan: '/ho-so',
          queryParams: { tab: 'bang-diem' },
          icon: 'ho-so',
          mauTag: 'geekblue',
          nhanTag: 'Xem bảng điểm',
        },
      );
    }

    if (laGv) {
      const svDeXuatCho = this.viecCho.gvSvDeXuatCho();
      const svDangKyCho = this.viecCho.gvSvDangKyCho();
      const dangQuanLy = this.viecCho
        .gvDeTai()
        .filter((d) => d.trangThaiDuyet === 'DaDuyet').length;
      const svHuongDan = this.viecCho.gvTienDo().length;
      const tienDoCho = this.viecCho.gvTienDoCanXuLy();
      const quyenDoc = this.viecCho.gvQuyenCanDoc().length;
      const banCuoi = this.viecCho.gvBanCuoiCho().length;

      ds.push(
        {
          nhom: 'Giảng viên',
          nhan: 'Sinh viên đề xuất đề tài',
          moTa: 'Xem đề tài do SV tự đề xuất, bấm Nhận hướng dẫn hoặc Từ chối để chuyển Bộ môn duyệt',
          duongDan: '/de-tai',
          queryParams: { tab: 'gv', loc: 'SV_DE_XUAT' },
          icon: 'sv-de-xuat',
          soLuong: svDeXuatCho,
          mauTag: svDeXuatCho > 0 ? 'orange' : 'default',
          nhanTag: svDeXuatCho > 0 ? `${svDeXuatCho} chờ xác nhận` : 'Không có đề xuất chờ',
          canXacNhan: svDeXuatCho > 0,
          nhanNut: 'Xác nhận đề xuất',
        },
        {
          nhom: 'Giảng viên',
          nhan: 'Đề tài đang quản lý',
          moTa: 'Đề xuất đề tài mới và duyệt sinh viên đăng ký nguyện vọng vào đề tài đã duyệt',
          duongDan: '/de-tai',
          queryParams: svDangKyCho > 0 ? { tab: 'gv', loc: 'CHO_DUYET_SV' } : { tab: 'gv' },
          icon: 'de-tai-quan-ly',
          soLuong: svDangKyCho > 0 ? svDangKyCho : dangQuanLy,
          mauTag: svDangKyCho > 0 ? 'orange' : 'blue',
          nhanTag:
            svDangKyCho > 0 ? `${svDangKyCho} SV chờ duyệt NV` : `${dangQuanLy} đề tài đã duyệt`,
          canXacNhan: svDangKyCho > 0,
          nhanNut: 'Duyệt nguyện vọng SV',
        },
        {
          nhom: 'Giảng viên hướng dẫn',
          nhan: 'Sinh viên đang hướng dẫn & Phiếu giao NV',
          moTa: 'Lập phiếu giao nhiệm vụ PDF, chấm nhận xét 3 mốc tiến độ và duyệt đơn gia hạn',
          duongDan: '/tien-do',
          queryParams: { tab: 'gv' },
          icon: 'phieu-giao-nv',
          soLuong: tienDoCho > 0 ? tienDoCho : svHuongDan,
          mauTag: tienDoCho > 0 ? 'orange' : 'cyan',
          nhanTag:
            tienDoCho > 0 ? `${tienDoCho} cần lập phiếu / duyệt đơn` : `${svHuongDan} sinh viên`,
          canXacNhan: tienDoCho > 0,
          nhanNut: 'Xử lý tiến độ',
        },
        {
          nhom: 'GVHD & GV đọc duyệt',
          nhan: 'Đọc duyệt quyển & Xác nhận bản cuối',
          moTa: 'Ghi ý kiến GVHD, chấm điểm đọc duyệt GVĐD và xác nhận bản cuối trước khi lưu trữ',
          duongDan: '/quyen',
          queryParams: { tab: 'gv' },
          icon: 'doc-duyet-quyen',
          soLuong: quyenDoc + banCuoi,
          mauTag: quyenDoc + banCuoi > 0 ? 'orange' : 'default',
          nhanTag: `${quyenDoc} quyển · ${banCuoi} bản cuối`,
          canXacNhan: quyenDoc + banCuoi > 0,
          nhanNut: 'Đọc & xác nhận ngay',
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
      const choDuyet = this.viecCho.bmDeTaiChoDuyet();
      const chuaGvhd = this.viecCho.bmChuaCoGvhd();
      const donCho = this.viecCho.bmDonDieuChinhCho();
      const treHan = this.viecCho.bmGvddTreHan().length;
      const tongBmDeTai = choDuyet + chuaGvhd + donCho;

      ds.push(
        {
          nhom: 'Trưởng Bộ môn',
          nhan: 'Duyệt đề tài & Phân công GVHD / GVĐD',
          moTa: 'Duyệt đề tài mới, gợi ý & xác nhận phân công hàng loạt và xử lý đơn đổi GVHD / đề tài',
          duongDan: '/de-tai',
          queryParams: {
            tab: 'bm',
            phan:
              choDuyet > 0 ? 'duyet' : chuaGvhd > 0 ? 'phan-cong' : donCho > 0 ? 'don' : 'duyet',
          },
          icon: 'phan-cong-bm',
          soLuong: tongBmDeTai,
          mauTag: tongBmDeTai > 0 ? 'orange' : 'green',
          nhanTag: `${choDuyet} đề tài chờ · ${chuaGvhd} SV chưa GVHD`,
          canXacNhan: tongBmDeTai > 0,
          nhanNut: choDuyet > 0 ? 'Duyệt đề tài ngay' : 'Phân công ngay',
        },
        {
          nhom: 'Trưởng Bộ môn',
          nhan: 'Giám sát tiến độ Bộ môn & Đơn xin dừng',
          moTa: 'Theo dõi sinh viên trễ mốc tiến độ trong bộ môn và xử lý đơn xin dừng ĐATN',
          duongDan: '/tien-do',
          queryParams: { tab: 'bm' },
          icon: 'giam-sat-bm',
        },
        {
          nhom: 'Trưởng Bộ môn',
          nhan: 'GVĐD quá hạn & Kiểm tra đạo văn / Bản bảo vệ',
          moTa: 'Thay GVĐD quá hạn, nhập đạo văn thủ công và đánh dấu bản bảo vệ',
          duongDan: '/quyen',
          queryParams: { tab: 'bm' },
          icon: 'kiem-tra-dao-van',
          soLuong: treHan,
          mauTag: treHan > 0 ? 'red' : 'default',
          nhanTag: treHan > 0 ? `${treHan} GVĐD trễ hạn` : 'Không có trễ hạn',
          canXacNhan: treHan > 0,
          nhanNut: 'Thay GVĐD trễ hạn',
        },
      );
    }

    if (laPdt) {
      const donCho = this.viecCho.soDonChoXuLy();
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
          canXacNhan: donCho > 0,
          nhanNut: 'Duyệt đơn ngay',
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
      const choTiepNhan = this.viecCho.thuVienBanCuoi().length;
      const duDk = this.viecCho.thuVienBanCuoi().filter((x) => x.gvhdDongY).length;
      ds.push({
        nhom: 'Thư viện',
        nhan: 'Hàng đợi tiếp nhận & Lưu trữ bản cuối',
        moTa: 'Kiểm tra bản cuối đã được GVHD xác nhận và bấm Tiếp nhận để hoàn tất hồ sơ SV',
        duongDan: '/thu-vien',
        icon: 'thu-vien',
        soLuong: duDk,
        mauTag: duDk > 0 ? 'green' : 'default',
        nhanTag: `${duDk} đủ ĐK tiếp nhận / ${choTiepNhan} hồ sơ`,
        canXacNhan: duDk > 0,
        nhanNut: 'Tiếp nhận ngay',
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

  /** Danh sách việc đang có mục tồn đọng chờ xác nhận ngay. */
  protected readonly viecCanXacNhanNgay = computed(() =>
    this.theCongViec().filter((v) => v.canXacNhan && (v.soLuong ?? 0) > 0),
  );

  /** Trạng thái gọi GET /api/v1/ping; gọi lại mỗi khi `reloadCount` thay đổi. */
  protected readonly ping = toSignal(
    toObservable(this.reloadCount).pipe(
      switchMap(() =>
        this.system.ping().pipe(
          map((data): PingState => ({ status: 'ok', data })),
          catchError(() => of<PingState>({ status: 'error' })),
          startWith<PingState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as PingState },
  );

  protected reload(): void {
    this.reloadCount.update((n) => n + 1);
    this.viecCho.lamMoi();
  }

  /** Xác định thanh hành trình 6 bước ĐATN cho một hồ sơ Sinh viên. */
  protected cacBuocHanhTrinh(h: HoSoCuaToiXetGiaoItem): BuocHanhTrinhSv[] {
    const buocHienTai = this.soBuocHienTaiSv(h.trangThai, !!h.tenDeTai, h.daCoQuyetDinhGiao);
    const dinhNghia: { so: number; nhan: string; duongDan: string }[] = [
      { so: 1, nhan: 'Xét điều kiện', duongDan: '/ho-so' },
      { so: 2, nhan: 'Đề tài & GVHD', duongDan: '/de-tai' },
      { so: 3, nhan: 'Tiến độ 3 mốc', duongDan: '/tien-do' },
      { so: 4, nhan: 'Nộp & duyệt quyển', duongDan: '/quyen' },
      { so: 5, nhan: 'Bảo vệ ĐATN', duongDan: '/lich-cua-toi' },
      { so: 6, nhan: 'Bản cuối & Thư viện', duongDan: '/quyen' },
    ];
    return dinhNghia.map((b) => ({
      ...b,
      trangThai:
        h.trangThai === 'HOAN_TAT' || b.so < buocHienTai
          ? 'done'
          : b.so === buocHienTai
            ? 'current'
            : 'upcoming',
    }));
  }

  /** Gợi ý 1 nút hành động tiếp theo rõ ràng nhất cho Sinh viên theo trạng thái hồ sơ hiện tại. */
  protected buocTiepTheoSv(h: HoSoCuaToiXetGiaoItem): GoiYBuocSv {
    switch (h.trangThai) {
      case 'CHO_XET':
        if (!h.tenDeTai) {
          return {
            tieuDe: 'Bước hiện tại: Chọn nguyện vọng hoặc Tự đề xuất đề tài',
            moTa: 'Bạn chưa có đề tài chính thức trong đợt này. Hãy chọn tối đa 5 nguyện vọng hoặc tự đề xuất đề tài với giảng viên.',
            nhanNut: 'Chọn nguyện vọng / Đề xuất đề tài',
            duongDan: '/de-tai',
          };
        }
        return {
          tieuDe: 'Đã có đề tài – Chờ quyết định giao & ngày bắt đầu đợt',
          moTa: 'Kiểm tra kết quả xét điều kiện giao và theo dõi thông tin phân công giảng viên.',
          nhanNut: 'Xem đề tài & kết quả xét',
          duongDan: '/de-tai',
        };
      case 'DA_GIAO':
        return {
          tieuDe: 'Đã có quyết định giao ĐATN – Chờ ngày bắt đầu thực hiện',
          moTa: 'Kiểm tra thông tin đề tài, giảng viên hướng dẫn và chuẩn bị đề cương cho mốc 1.',
          nhanNut: 'Xem đề tài & GVHD',
          duongDan: '/de-tai',
        };
      case 'DANG_THUC_HIEN':
        return {
          tieuDe: 'Bước hiện tại: Thực hiện ĐATN & Báo cáo tiến độ 3 mốc',
          moTa: 'Tải phiếu giao nhiệm vụ và nộp báo cáo đúng hạn các mốc tuần 3–4, 8–9, 12–13; đủ điều kiện thì nộp quyển PDF.',
          nhanNut: 'Nộp báo cáo tiến độ 3 mốc',
          duongDan: '/tien-do',
        };
      case 'DA_NOP_QUYEN':
        return {
          tieuDe: 'Bước hiện tại: Đang chờ GVHD & GVĐD đọc duyệt quyển',
          moTa: 'Theo dõi kết quả đọc duyệt quyển và chuẩn bị nếu có yêu cầu chỉnh sửa.',
          nhanNut: 'Theo dõi trạng thái quyển',
          duongDan: '/quyen',
        };
      case 'YEU_CAU_CHINH_SUA':
        return {
          tieuDe: 'Cần thực hiện ngay: Nộp lại bản quyển chỉnh sửa theo yêu cầu GVĐD',
          moTa: 'Giảng viên đọc duyệt đã yêu cầu sửa gấp. Vui lòng tải bản PDF đã chỉnh sửa lên trước hạn.',
          nhanNut: 'Nộp bản chỉnh sửa ngay',
          duongDan: '/quyen',
        };
      case 'DUOC_BAO_VE':
        return {
          tieuDe: 'Bước hiện tại: Đủ điều kiện bảo vệ – Xem lịch & phòng bảo vệ',
          moTa: 'Kiểm tra ngày, ca, phòng và hội đồng bảo vệ ĐATN của bạn.',
          nhanNut: 'Xem lịch bảo vệ của tôi',
          duongDan: '/lich-cua-toi',
        };
      case 'DAT':
      case 'CHO_BAN_CUOI':
        return {
          tieuDe: 'Bước cuối: Nộp PDF bản cuối để GVHD xác nhận & Thư viện lưu trữ',
          moTa: 'Hồ sơ đã bảo vệ đạt. Hãy nộp bản cuối hoàn chỉnh để hoàn tất quy trình tốt nghiệp.',
          nhanNut: 'Nộp / theo dõi bản cuối',
          duongDan: '/quyen',
        };
      case 'HOAN_TAT':
        return {
          tieuDe: 'Hoàn tất toàn bộ quy trình ĐATN',
          moTa: 'Bản cuối đã được Thư viện tiếp nhận lưu trữ. Bạn có thể xem lại toàn bộ dòng thời gian hồ sơ.',
          nhanNut: 'Xem hồ sơ & bảng điểm',
          duongDan: '/ho-so',
        };
      default:
        return {
          tieuDe: 'Kiểm tra chi tiết hồ sơ & điều kiện học tập',
          moTa: 'Xem chi tiết lý do xét duyệt, khiếu nại hoặc đăng ký đợt tiếp theo nếu cần.',
          nhanNut: 'Mở hồ sơ ĐATN của tôi',
          duongDan: '/ho-so',
        };
    }
  }

  private soBuocHienTaiSv(tt: TrangThaiSvTrongDot, coDeTai: boolean, daCoQd: boolean): number {
    switch (tt) {
      case 'CHO_XET':
      case 'KHONG_DU_DK':
      case 'KHONG_DU_DK_CHUYEN_THAY_THE':
        return coDeTai || daCoQd ? 2 : 2;
      case 'DA_GIAO':
      case 'DANG_THUC_HIEN':
      case 'TAM_DUNG':
        return 3;
      case 'DA_NOP_QUYEN':
      case 'YEU_CAU_CHINH_SUA':
      case 'HOAN_BAO_VE':
        return 4;
      case 'DUOC_BAO_VE':
      case 'DA_BAO_VE':
        return 5;
      case 'DAT':
      case 'CHO_BAN_CUOI':
      case 'HOAN_TAT':
        return 6;
      default:
        return 1;
    }
  }
}
