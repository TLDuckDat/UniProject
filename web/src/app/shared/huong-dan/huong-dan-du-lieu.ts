import { Quyen } from '../../core/auth/quyen';

export type ActorKey =
  | 'QuanTri'
  | 'PhongDaoTao'
  | 'LanhDaoKhoa'
  | 'TruongBoMon'
  | 'GiaoVu'
  | 'GiangVien'
  | 'ThuVien'
  | 'SinhVien';

export interface HuongDanActor {
  key: ActorKey;
  ten: string;
  moTaNgan: string;
  loTrinhTongQuat: string[];
  manHinh: { nhan: string; duongDan: string; ghiChu: string }[];
  luuY: string[];
}

export interface HuongDanManHinhMuc {
  key: string;
  vaiTroNhan: string;
  tieuDe: string;
  /** Hiện mục này nếu người dùng có ÍT NHẤT một vai trò hoặc quyền bên dưới (để trống = luôn hiện). */
  vaiTros?: string[];
  quyens?: string[];
  buoc: string[];
  meo?: string;
}

export const HUONG_DAN_ACTORS: readonly HuongDanActor[] = [
  {
    key: 'QuanTri',
    ten: 'Quản trị hệ thống',
    moTaNgan:
      'Thiết lập danh mục nền, quy chế (RuleSet), đồng bộ dữ liệu, quản lý tài khoản và đóng vai kiểm thử.',
    loTrinhTongQuat: [
      '1. Kiểm tra & cập nhật Danh mục theo thứ tự: Cơ sở → Khoa → Bộ môn → Giảng viên → Chương trình đào tạo → Học phần.',
      '2. Thiết lập RuleSet (ngưỡng tín chỉ nợ tối đa, GPA bảo vệ/tốt nghiệp, trọng số QT/HĐ, ngưỡng đạo văn) và gán cho các khóa học.',
      '3. Import CSV sinh viên & bảng điểm từ Phòng ĐT / QLDT tại mục «Import đồng bộ», cấu hình Phòng bảo vệ.',
      '4. Cấp tài khoản nội bộ & phân vai trò đúng phạm vi (Cơ sở / Khoa / Bộ môn) tại «Quản trị → Tài khoản».',
      '5. Dùng nút «Đổi vai» (phím tắt Ctrl+K ở thanh trên cùng) để tạm đóng vai từng Actor kiểm thử quy trình ĐATN.',
    ],
    manHinh: [
      {
        nhan: 'Danh mục hệ thống',
        duongDan: '/quan-tri',
        ghiChu: 'Cơ sở, Khoa, Bộ môn, Giảng viên, CTĐT, Học phần (để trống mã để tự tăng).',
      },
      {
        nhan: 'RuleSet & Tham số',
        duongDan: '/quan-tri/rule-set',
        ghiChu: 'Cấu hình ngưỡng học vụ A01–G06 theo từng khóa tuyển sinh.',
      },
      {
        nhan: 'Import đồng bộ',
        duongDan: '/quan-tri/import',
        ghiChu: 'Nhập file CSV sinh viên, điểm thi và thông tin tiến độ.',
      },
      {
        nhan: 'Tài khoản & Chuyển vai trò',
        duongDan: '/quan-tri/chuyen-vai-tro',
        ghiChu:
          'Đóng vai PĐT, LĐ Khoa, TBM, Giáo vụ, GV, Thư viện hoặc Sinh viên để demo/kiểm thử.',
      },
    ],
    luuY: [
      'Tài khoản admin mặc định chỉ mang vai trò Quản trị nên sẽ bị chặn 403 nếu mở trực tiếp link của PĐT/BM/SV — hãy dùng «Đổi vai» (Ctrl+K) hoặc đăng nhập đúng tài khoản nghiệp vụ.',
      'Ở mọi form tạo mới, bỏ trống trường Mã (GV, Khoa, BM, RuleSet…) hệ thống tự sinh mã tăng dần dễ hiểu.',
    ],
  },
  {
    key: 'PhongDaoTao',
    ten: 'Phòng Đào tạo',
    moTaNgan:
      'Điều phối toàn bộ vòng đời Đợt ĐATN: mở đợt, xét giao, ban hành quyết định, xét bảo vệ, chốt điểm và xét tốt nghiệp.',
    loTrinhTongQuat: [
      '1. Khai báo ngày kết thúc học kỳ liền kề (D01) tại «Lịch học kỳ» trước khi mở đợt mới.',
      '2. Vào «Đợt ĐATN & xét điều kiện» → «Mở đợt mới» (bỏ trống Mã đợt sẽ tự tăng DOT001…; thời lượng 12–13 tuần).',
      '3. Trong Chi tiết đợt → Tab «Sinh viên»: thêm danh sách ứng viên và bấm «Chạy xét điều kiện giao» (rule A01–A21), xem snapshot giải trình và duyệt khiếu nại ở tab «Khiếu nại».',
      '4. Sau khi Bộ môn duyệt đề tài & phân công GVHD/GVĐD, vào Tab «Quyết định giao» chọn SV Đủ ĐK và ghi nhận Quyết định (số QĐ tự tăng nếu để trống).',
      '5. Cuối đợt: vào «Xét điều kiện bảo vệ» → theo dõi «Chấm điểm bảo vệ» & bấm Chốt điểm → «Xét tốt nghiệp» (G01–G06) → Xuất Excel báo cáo.',
      '6. Tại «Quản lý PĐT»: xử lý Hộp đơn (tạm dừng, phúc khảo), Hồ sơ liêm chính và Ban hành / Điều chỉnh Quyết định (gắn bản scan PDF trước khi Ban hành).',
    ],
    manHinh: [
      {
        nhan: 'Lịch học kỳ (D01)',
        duongDan: '/lich-hoc-ky',
        ghiChu: 'Nhập ngày kết thúc học kỳ để tính hạn hoãn bảo vệ.',
      },
      {
        nhan: 'Đợt ĐATN & xét điều kiện',
        duongDan: '/dot-datn',
        ghiChu: 'Tạo đợt mới, xét điều kiện giao, QĐ giao, xét bảo vệ, chấm điểm & tốt nghiệp.',
      },
      {
        nhan: 'Hộp đơn chờ xử lý',
        duongDan: '/quan-ly-pdt/hop-don',
        ghiChu: 'Duyệt đơn tạm dừng (T05) và theo dõi đơn phúc khảo điểm (F05).',
      },
      {
        nhan: 'Ban hành Quyết định',
        duongDan: '/quan-ly-pdt/quyet-dinh',
        ghiChu: 'Quản lý vòng đời Nháp → Gắn scan → Ban hành → Điều chỉnh.',
      },
      {
        nhan: 'Hồ sơ liêm chính',
        duongDan: '/quan-ly-pdt/liem-chinh',
        ghiChu: 'Ghi nhận xử lý vi phạm đạo văn > ngưỡng cho phép.',
      },
    ],
    luuY: [
      'Hội đồng bảo vệ cần được Phòng ĐT ghi nhận Quyết định thành lập (tại «Hội đồng bảo vệ») thì Giáo vụ mới xếp lịch và mở phiên được.',
      'Quyết định sau khi Ban hành sẽ khóa dữ liệu liên quan; muốn chỉnh sửa phải lập Quyết định điều chỉnh.',
    ],
  },
  {
    key: 'LanhDaoKhoa',
    ten: 'Lãnh đạo Khoa',
    moTaNgan: 'Đề xuất cơ cấu Hội đồng bảo vệ cấp Khoa và theo dõi tiến trình từng đợt ĐATN.',
    loTrinhTongQuat: [
      '1. Vào «Đợt ĐATN & xét điều kiện» → chọn đợt đang mở → bấm «Hội đồng bảo vệ».',
      '2. Bấm «Đề xuất Hội đồng»: bỏ trống Mã HĐ để tự tăng HD001…, chọn Khoa, Hình thức (Trực tiếp / Trực tuyến) và thêm thành viên (Chủ tịch, Thư ký, Ủy viên – tối thiểu 3 người theo rule E01).',
      '3. Nếu chọn Trực tuyến (E08): nhập Link ghi hình và cập nhật xác nhận đồng ý trực tuyến của từng thành viên.',
      '4. Khi Hội đồng ở trạng thái Nháp (chưa có QĐ của PĐT), có thể sửa tên/mã hoặc thay đổi thành viên trước khi trình Phòng ĐT ra Quyết định thành lập.',
    ],
    manHinh: [
      {
        nhan: 'Danh sách Đợt ĐATN',
        duongDan: '/dot-datn',
        ghiChu: 'Chọn đợt cần lập Hội đồng cho Khoa.',
      },
      {
        nhan: 'Đề tài & phân công',
        duongDan: '/de-tai',
        ghiChu: 'Theo dõi tình hình đề tài trong phạm vi Khoa.',
      },
    ],
    luuY: [
      'Khi kéo thanh chọn giảng viên bị hẹp, bạn có thể kéo rộng cạnh trái Ngăn kéo (Drawer) để thao tác thoải mái hơn.',
      'Sau khi Phòng ĐT đã ghi nhận QĐ thành lập Hội đồng, việc thay thành viên (E04) cần kèm Quyết định thay thế.',
    ],
  },
  {
    key: 'TruongBoMon',
    ten: 'Trưởng Bộ môn',
    moTaNgan:
      'Duyệt ngân hàng đề tài, điều phối phân công GVHD/GVĐD theo tải quota, xử lý đơn điều chỉnh và giám sát tiến độ/quyển.',
    loTrinhTongQuat: [
      '1. Vào «Đề tài & phân công» → Tab «Duyệt & phân công»: kiểm tra các đề tài mới do GV/SV đề xuất và bấm Duyệt hoặc Từ chối.',
      '2. Quan sát thẻ «Tải giảng viên trong đợt» (Thấp / Vừa / Đủ quota / Vượt quota), sau đó gán GVHD, GVĐD (giảng viên phản biện) và Đồng HD cho từng sinh viên chưa phân công; tích «Duyệt ngoại lệ quota» (B03) nếu thực sự cần.',
      '3. Xử lý các «Đơn đổi GVHD / đổi đề tài» (B08/B09) của sinh viên; số QĐ điều chỉnh có thể để trống để tự tăng.',
      '4. Vào «Tiến độ 3 mốc» → Tab «Bộ môn – theo dõi» để rà sinh viên chậm tiến độ và duyệt đơn xin dừng ĐATN (C04).',
      '5. Vào «Nộp & đọc quyển» → Tab «Bộ môn – GVĐD trễ hạn» để thay GVĐD quá hạn đọc duyệt (D09) và đánh dấu «Bản bảo vệ».',
    ],
    manHinh: [
      {
        nhan: 'Duyệt đề tài & Phân công',
        duongDan: '/de-tai',
        ghiChu: 'Tab Trưởng Bộ môn: duyệt đề tài, phân công GVHD/GVĐD, xử lý đơn B08/B09.',
      },
      {
        nhan: 'Giám sát tiến độ Bộ môn',
        duongDan: '/tien-do',
        ghiChu: 'Theo dõi sinh viên trễ mốc và duyệt đơn xin dừng thực hiện.',
      },
      {
        nhan: 'Quản lý quyển & GVĐD trễ hạn',
        duongDan: '/quyen',
        ghiChu: 'Thay phản biện trễ hạn và đánh dấu bản chính thức bảo vệ.',
      },
    ],
    luuY: [
      'GVĐD là Giảng viên đọc duyệt / phản biện (khác với GVHD theo rule B06 và không nằm trong danh sách xung đột lợi ích B07).',
      'Thẻ tải GV tự động tính cả vai trò GVHD, GVĐD và Đồng hướng dẫn còn hiệu lực trong đợt.',
    ],
  },
  {
    key: 'GiaoVu',
    ten: 'Giáo vụ Khoa',
    moTaNgan:
      'Quản lý phòng bảo vệ, cấu hình ca thi, xếp lịch sinh viên vào Hội đồng và mở phiên bảo vệ.',
    loTrinhTongQuat: [
      '1. Vào «Đợt ĐATN & xét điều kiện» → mở chi tiết đợt → vào «Phòng bảo vệ» kiểm tra danh sách phòng và sức chứa.',
      '2. Vào «Xếp lịch bảo vệ»: cấu hình giờ từng ca → mở «Gợi ý xếp lịch» để hệ thống tự xếp hoặc kéo thả từng sinh viên đủ ĐK vào ô (Ca, Phòng, Hội đồng).',
      '3. Lưu lịch bảo vệ (hệ thống tự cảnh báo trùng phòng, trùng ca hoặc giảng viên hội đồng kẹt lịch) và xuất PDF lịch theo Hội đồng.',
      '4. Tới ngày bảo vệ, vào «Phiên bảo vệ»: điểm danh thành viên hội đồng (E01/E08), bấm «Mở phiên» (tự loại SV phát sinh kỷ luật E12) và ghi nhận vắng có/không lý do.',
    ],
    manHinh: [
      {
        nhan: 'Đợt ĐATN (lối vào Xếp lịch & Phòng)',
        duongDan: '/dot-datn',
        ghiChu: 'Chọn đợt để vào Hội đồng, Phòng bảo vệ, Xếp lịch và Phiên bảo vệ.',
      },
    ],
    luuY: [
      'Chỉ sinh viên ở trạng thái DUOC_BAO_VE (đã được PĐT xét bảo vệ) mới xuất hiện trong danh sách «Chờ xếp lịch».',
      'Có thể kéo rộng thanh danh sách sinh viên chờ bên trái ở màn hình Xếp lịch để dễ theo dõi.',
    ],
  },
  {
    key: 'GiangVien',
    ten: 'Giảng viên (GVHD · GVĐD · Hội đồng)',
    moTaNgan:
      'Đề xuất đề tài, hướng dẫn & nhận xét 3 mốc tiến độ, đọc duyệt phản biện (GVĐD), xác nhận bản cuối và chấm điểm Hội đồng.',
    loTrinhTongQuat: [
      '1. Tại «Đề tài & phân công» (Tab Đề tài của tôi): đề xuất đề tài mới, xác nhận đề tài sinh viên tự đề xuất (B04) và duyệt nguyện vọng đăng ký.',
      '2. Tại «Tiến độ 3 mốc» (Tab Hướng dẫn – nhận xét): lập Phiếu giao nhiệm vụ PDF cho SV, chấm & nhận xét báo cáo 3 mốc, duyệt đơn xin gia hạn (C05).',
      '3. Tại «Nộp & đọc quyển» (Tab Hướng dẫn & đọc duyệt): ghi ý kiến GVHD cho SV đủ điều kiện ra bảo vệ; nếu là GVĐD thì chấm đọc duyệt phản biện (Đồng ý / Yêu cầu sửa gấp / Không đồng ý).',
      '4. Tại «Hội đồng & bảo vệ» & «Lịch của tôi»: xác nhận trực tuyến (E08), nhập & nộp phiếu điểm thành viên Hội đồng; Thư ký lập biên bản (và nhập hộ phiếu khi cần E11); Chủ tịch xác nhận khi chênh điểm >= 2.0 (E10).',
      '5. Sau bảo vệ: GVHD xác nhận bản cuối tại «Nộp & đọc quyển» để Thư viện tiếp nhận lưu trữ.',
    ],
    manHinh: [
      {
        nhan: 'Đề tài của tôi',
        duongDan: '/de-tai',
        ghiChu: 'Đề xuất đề tài và duyệt sinh viên đăng ký.',
      },
      {
        nhan: 'Hướng dẫn – nhận xét tiến độ',
        duongDan: '/tien-do',
        ghiChu: 'Phiếu giao nhiệm vụ, chấm 3 mốc tiến độ, gia hạn.',
      },
      {
        nhan: 'Ý kiến GVHD & Đọc duyệt GVĐD',
        duongDan: '/quyen',
        ghiChu: 'Đánh giá quyển ĐATN và xác nhận bản cuối sau bảo vệ.',
      },
      {
        nhan: 'Hội đồng & bảo vệ',
        duongDan: '/hoi-dong',
        ghiChu: 'Chấm phiếu điểm, lập biên bản (Thư ký) và xác nhận điểm (Chủ tịch).',
      },
      {
        nhan: 'Lịch của tôi',
        duongDan: '/lich-cua-toi',
        ghiChu: 'Xem thời gian, phòng và ca các hội đồng mình tham gia.',
      },
    ],
    luuY: [
      'Thành viên Hội đồng sau khi nhập điểm cần bấm «Nộp phiếu» để hệ thống khóa phiếu và tính điểm tổng hợp.',
      'Nếu không giải trình được bảo vệ (F04), hãy tích cờ tương ứng ngay trên phiếu điểm.',
    ],
  },
  {
    key: 'ThuVien',
    ten: 'Thư viện',
    moTaNgan:
      'Kiểm tra và tiếp nhận bản cuối lưu trữ sau khi sinh viên bảo vệ đạt và được GVHD xác nhận.',
    loTrinhTongQuat: [
      '1. Mở mục «Tiếp nhận bản cuối» trên thanh điều hướng.',
      '2. Kiểm tra cột «GVHD xác nhận»: chỉ những hồ sơ GVHD đã chọn Đồng ý mới đủ điều kiện tiếp nhận.',
      '3. Tải xem tệp PDF bản cuối để kiểm tra quy cách định dạng, sau đó bấm «Tiếp nhận» để hoàn tất đồ án (trạng thái chuyển HOAN_TAT).',
    ],
    manHinh: [
      {
        nhan: 'Hàng đợi tiếp nhận bản cuối',
        duongDan: '/thu-vien',
        ghiChu: 'Kiểm tra xác nhận GVHD và bấm Tiếp nhận.',
      },
    ],
    luuY: ['Nếu GVHD chưa xác nhận bản cuối, nút Tiếp nhận sẽ bị khóa để đảm bảo đúng quy trình.'],
  },
  {
    key: 'SinhVien',
    ten: 'Sinh viên',
    moTaNgan:
      'Theo dõi kết quả xét giao, đăng ký đề tài, nộp báo cáo 3 mốc, nộp quyển bảo vệ, xem lịch thi và hoàn tất bản cuối.',
    loTrinhTongQuat: [
      '1. Tại «Hồ sơ ĐATN của tôi»: kiểm tra bảng điểm toàn khóa, kết quả tự đánh giá điều kiện làm ĐATN (G1–G3) và bảo vệ (K1–K6); gửi khiếu nại nếu số liệu tín chỉ/điểm có sai lệch, hoặc đăng ký làm lại nếu thuộc diện học lại/hoãn.',
      '2. Tại «Đề tài & phân công»: khi đã Đủ ĐK, đăng ký tối đa 3 nguyện vọng đề tài hoặc tự đề xuất đề tài mới với GVHD (B04); nếu đã nhận QĐ giao mà cần đổi GVHD/tên đề tài thì gửi đơn điều chỉnh (B08/B09).',
      '3. Tại «Tiến độ 3 mốc»: tải PDF Phiếu giao nhiệm vụ, nộp báo cáo từng mốc M1–M3 đúng hạn và xem nhận xét của GVHD (có thể xin gia hạn C05 nếu cần).',
      '4. Tại «Nộp & đọc quyển»: nộp bản PDF quyển ĐATN để GVHD và GVĐD đọc duyệt; nếu GVĐD yêu cầu sửa gấp (D06–D08), nộp lại «Bản sửa gấp» đúng hạn.',
      '5. Tại «Lịch của tôi»: xem ngày, ca, phòng bảo vệ; nếu gặp lý do bất khả kháng (ốm đau/tai nạn), nộp minh chứng PDF xin hoãn (E06). Sau khi bảo vệ đạt, nộp lại «Bản cuối» để GVHD duyệt và Thư viện tiếp nhận.',
    ],
    manHinh: [
      {
        nhan: 'Hồ sơ ĐATN của tôi',
        duongDan: '/ho-so',
        ghiChu: 'Bảng điểm, kết quả xét điều kiện, dòng thời gian, đơn từ.',
      },
      {
        nhan: 'Đề tài & nguyện vọng',
        duongDan: '/de-tai',
        ghiChu: 'Đăng ký nguyện vọng hoặc tự đề xuất đề tài.',
      },
      {
        nhan: 'Tiến độ 3 mốc',
        duongDan: '/tien-do',
        ghiChu: 'Nộp báo cáo tiến độ và xin gia hạn.',
      },
      {
        nhan: 'Nộp quyển & Bản cuối',
        duongDan: '/quyen',
        ghiChu: 'Nộp quyển phản biện, bản sửa gấp và bản cuối.',
      },
      {
        nhan: 'Lịch của tôi',
        duongDan: '/lich-cua-toi',
        ghiChu: 'Xem lịch bảo vệ hoặc nộp minh chứng xin hoãn.',
      },
    ],
    luuY: [
      'Luôn theo dõi tab «Dòng thời gian» trong Hồ sơ của tôi để biết chính xác trạng thái hiện tại và việc cần làm tiếp theo.',
      'Nếu bạn bật hoặc muốn ẩn các khung hướng dẫn màu cam/xanh trên trang, hãy vào «Tài khoản của tôi» để tắt/bật lại.',
    ],
  },
];

export const HUONG_DAN_THEO_MUC: Record<string, readonly HuongDanManHinhMuc[]> = {
  'trang-chu': [
    {
      key: 'tc-qt',
      vaiTroNhan: 'Quản trị hệ thống',
      tieuDe: 'Quy trình bắt đầu cho Quản trị hệ thống',
      vaiTros: ['QuanTri'],
      buoc: [
        'Quản lý cấu trúc đơn vị, giảng viên, RuleSet và Import dữ liệu đầu kỳ ở khu «Quản trị hệ thống».',
        'Dùng nút «Đổi vai» (Ctrl+K) ở góc trên bên phải để tạm đóng vai Phòng Đào tạo, Trưởng Bộ môn, Giảng viên hoặc Sinh viên kiểm thử nghiệp vụ.',
      ],
      meo: 'Tài khoản admin không trực tiếp tạo đợt hoặc phân công ĐATN; cần đổi vai sang tài khoản Phòng ĐT (pdt) hoặc Bộ môn (ttdung) để thao tác.',
    },
    {
      key: 'tc-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Nhiệm vụ trọng tâm của Phòng Đào tạo',
      quyens: [Quyen.DotQuanLy],
      buoc: [
        'Mở đợt ĐATN mới, kiểm tra Lịch học kỳ (D01), thêm sinh viên và chạy xét điều kiện giao.',
        'Ghi nhận Quyết định giao ĐATN, Quyết định thành lập Hội đồng, chạy Xét bảo vệ, Chốt điểm và Xét tốt nghiệp.',
        'Xử lý đơn tại «Hộp đơn chờ xử lý» và ký ban hành văn bản tại «Quản lý PĐT → Quyết định».',
      ],
    },
    {
      key: 'tc-tbm',
      vaiTroNhan: 'Trưởng Bộ môn',
      tieuDe: 'Nhiệm vụ trọng tâm của Trưởng Bộ môn',
      quyens: [Quyen.PhanCongQuanLy],
      buoc: [
        'Duyệt đề tài mới, theo dõi tải giảng viên trong đợt và phân công đủ GVHD + GVĐD (giảng viên đọc duyệt/phản biện) tại «Đề tài & phân công».',
        'Xử lý đơn đổi GVHD / đổi đề tài (B08/B09), theo dõi SV trễ mốc (C01) và thay GVĐD quá hạn (D09).',
      ],
    },
    {
      key: 'tc-ldk',
      vaiTroNhan: 'Lãnh đạo Khoa',
      tieuDe: 'Nhiệm vụ trọng tâm của Lãnh đạo Khoa',
      quyens: [Quyen.HoiDongDeXuat],
      buoc: [
        'Vào «Đợt ĐATN & xét điều kiện» → mở đợt hiện hành → chọn «Hội đồng bảo vệ» để đề xuất cơ cấu Hội đồng cấp Khoa.',
      ],
    },
    {
      key: 'tc-gv',
      vaiTroNhan: 'Giáo vụ Khoa',
      tieuDe: 'Nhiệm vụ trọng tâm của Giáo vụ Khoa',
      vaiTros: ['GiaoVu'],
      buoc: [
        'Vào «Đợt ĐATN & xét điều kiện» → mở chi tiết đợt để quản lý «Phòng bảo vệ», «Xếp lịch bảo vệ» (giờ ca, gợi ý/xếp lịch, PDF) và «Phiên bảo vệ».',
      ],
    },
    {
      key: 'tc-gvhd',
      vaiTroNhan: 'Giảng viên',
      tieuDe: 'Quy trình hướng dẫn, đọc duyệt & chấm Hội đồng',
      vaiTros: ['GiangVien'],
      buoc: [
        'Đề xuất đề tài & duyệt SV đăng ký tại «Đề tài & phân công».',
        'Lập phiếu giao nhiệm vụ & chấm nhận xét 3 mốc tại «Tiến độ 3 mốc».',
        'Ghi ý kiến GVHD, chấm đọc duyệt GVĐD và xác nhận bản cuối tại «Nộp & đọc quyển».',
        'Chấm phiếu điểm & lập biên bản (nếu là Thư ký) tại «Hội đồng & bảo vệ».',
      ],
    },
    {
      key: 'tc-tv',
      vaiTroNhan: 'Thư viện',
      tieuDe: 'Quy trình tiếp nhận bản cuối lưu trữ',
      quyens: [Quyen.ThuVienTiepNhan],
      buoc: [
        'Vào «Tiếp nhận bản cuối», kiểm tra sinh viên đã được GVHD xác nhận đạt bản cuối, tải kiểm tra PDF và bấm «Tiếp nhận».',
      ],
    },
    {
      key: 'tc-sv',
      vaiTroNhan: 'Sinh viên',
      tieuDe: 'Lộ trình thực hiện ĐATN dành cho Sinh viên',
      quyens: [Quyen.HoSoCuaToi],
      buoc: [
        'Kiểm tra bảng điểm & kết quả xét giao tại «Hồ sơ ĐATN của tôi».',
        'Đăng ký nguyện vọng hoặc tự đề xuất đề tài tại «Đề tài & phân công».',
        'Nộp báo cáo 3 mốc đúng hạn tại «Tiến độ 3 mốc», nộp quyển tại «Nộp & đọc quyển», xem ngày thi tại «Lịch của tôi» và hoàn tất nộp Bản cuối sau bảo vệ.',
      ],
    },
  ],
  'dot-datn-danh-sach': [
    {
      key: 'dd-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Hướng dẫn mở và điều hành Đợt bảo vệ ĐATN',
      quyens: [Quyen.DotQuanLy],
      buoc: [
        'Bấm «Mở đợt mới» ở góc trên phải: nhập Tên đợt, Năm học (YYYY-YYYY), Học kỳ, Ngày bắt đầu, Số tuần (12–13) và Hạn nộp quyển. Trường «Mã đợt» có thể bỏ trống để hệ thống tự tăng (DOT001…).',
        'Mở «Chi tiết» từng đợt để: (1) Thêm sinh viên → (2) Chạy xét điều kiện giao → (3) Ghi nhận QĐ giao sau khi Bộ môn phân công → (4) Xét bảo vệ, Chấm điểm và Xét tốt nghiệp.',
        'Chọn «Thống kê & Báo cáo» để xem tổng quan số liệu và tải các file Excel báo cáo.',
      ],
      meo: 'Trước khi mở đợt mới, nhớ khai báo Ngày kết thúc học kỳ liền kề tại mục «Lịch học kỳ» để hệ thống tự tính hạn hoãn bảo vệ (D01).',
    },
    {
      key: 'dd-ldk',
      vaiTroNhan: 'Lãnh đạo Khoa',
      tieuDe: 'Lối vào Đề xuất Hội đồng cấp Khoa',
      quyens: [Quyen.HoiDongDeXuat],
      buoc: [
        'Chọn «Chi tiết» ở đợt ĐATN đang mở → bấm nút «Hội đồng bảo vệ» để lập danh sách Hội đồng cho Khoa.',
      ],
    },
    {
      key: 'dd-giaovu',
      vaiTroNhan: 'Giáo vụ Khoa',
      tieuDe: 'Lối vào Xếp lịch, Phòng thi & Phiên bảo vệ',
      quyens: [Quyen.LichBaoVeQuanLy],
      buoc: [
        'Chọn «Chi tiết» ở đợt ĐATN đang mở → dùng 4 nút điều hướng phía trên: «Hội đồng bảo vệ», «Xếp lịch bảo vệ», «Phiên bảo vệ», «Phòng bảo vệ».',
      ],
    },
  ],
  'dot-datn-chi-tiet': [
    {
      key: 'ctd-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Hướng dẫn thao tác trong Chi tiết đợt ĐATN',
      quyens: [Quyen.DotQuanLy],
      buoc: [
        'Tab «Sinh viên & xét giao»: bấm «Thêm SV» (thêm từng em hoặc lọc theo khóa/ngành), sau đó bấm «Chạy xét điều kiện giao» để rule engine đánh giá từng hồ sơ và lưu snapshot giải trình.',
        'Tab «Khiếu nại»: duyệt hoặc từ chối đơn khiếu nại xét giao do sinh viên gửi.',
        'Tab «Quyết định giao ĐATN»: chọn các sinh viên Đủ điều kiện ĐÃ có đề tài được Bộ môn phân công để ghi nhận Quyết định giao (bỏ trống Số QĐ sẽ tự tăng QD001…).',
        'Dùng dãy nút chức năng phía trên để chuyển sang Hội đồng, Xếp lịch, Xét bảo vệ, Chấm điểm, Xét tốt nghiệp và xuất Excel.',
      ],
    },
  ],
  'hoi-dong': [
    {
      key: 'hd-ldk',
      vaiTroNhan: 'Lãnh đạo Khoa / Phòng ĐT',
      tieuDe: 'Hướng dẫn đề xuất & duyệt Hội đồng bảo vệ',
      quyens: [Quyen.HoiDongDeXuat, Quyen.DotQuanLy],
      buoc: [
        'Lãnh đạo Khoa bấm «+ Đề xuất Hội đồng»: bỏ trống Mã HĐ để tự tăng (HD001…), chọn Khoa, Hình thức (Trực tiếp hoặc Trực tuyến) và thêm ít nhất 3 thành viên (Chủ tịch, Thư ký, Ủy viên).',
        'Nếu là Hội đồng Trực tuyến (E08): sau khi tạo, bấm «Cấu hình trực tuyến» để nhập Link ghi hình và đánh dấu các thành viên đồng ý.',
        'Phòng Đào tạo chọn Hội đồng Nháp → bấm «Ghi nhận QĐ thành lập» (Số QĐ tự tăng nếu để trống) để chuyển Hội đồng sang Đã duyệt.',
        'Thay thành viên (E04): khi Hội đồng đã có QĐ thành lập, nhập ngày ký QĐ thay thế (Số QĐ tự tăng nếu bỏ trống).',
      ],
      meo: 'Bạn có thể kéo viền trái của Ngăn kéo (Drawer) để mở rộng chiều ngang khi chọn giảng viên và xem thành viên.',
    },
  ],
  'xep-lich': [
    {
      key: 'xl-gv',
      vaiTroNhan: 'Giáo vụ Khoa / Phòng ĐT',
      tieuDe: 'Hướng dẫn xếp lịch bảo vệ',
      quyens: [Quyen.LichBaoVeQuanLy, Quyen.LichBaoVeXep, Quyen.DotQuanLy],
      buoc: [
        'Bước 1: Cấu hình khung giờ cho từng ca thi («Cấu hình giờ các ca») nếu đợt chưa thiết lập.',
        'Bước 2: Chọn Hội đồng ở lưới lịch, rồi kéo/chọn sinh viên ở cột «Chờ xếp lịch» bên trái thả vào ô (Ca, Phòng) mong muốn — hoặc bấm «Gợi ý xếp lịch» để hệ thống tự điền lịch không trùng.',
        'Bước 3: Kiểm tra cảnh báo xung đột (nếu có vi phạm trùng phòng/giảng viên), bấm «Lưu lịch» rồi xuất PDF lịch theo từng Hội đồng.',
      ],
      meo: 'Bạn có thể kéo đường viền phải của cột «Chờ xếp lịch» để mở rộng hoặc thu hẹp vùng danh sách sinh viên.',
    },
  ],
  'phien-bao-ve': [
    {
      key: 'pbv-gv',
      vaiTroNhan: 'Giáo vụ Khoa / Phòng ĐT',
      tieuDe: 'Hướng dẫn điểm danh & mở phiên bảo vệ',
      quyens: [Quyen.LichBaoVeQuanLy, Quyen.DotQuanLy],
      buoc: [
        'Chọn Hội đồng đã xếp lịch và đã có Quyết định thành lập.',
        'Đánh dấu tình trạng Có mặt của từng thành viên và bấm «Mở phiên» (hệ thống kiểm tra E01, E08 và tự rút SV phát sinh kỷ luật đình chỉ E12).',
        'Trong/sau buổi bảo vệ: ghi nhận «Vắng có lý do» (E06, chuyển HOAN_BAO_VE để bảo vệ bù) hoặc «Vắng không lý do» (E07, điểm 0) khi cần, hoặc duyệt minh chứng do SV nộp.',
      ],
    },
  ],
  'xet-bao-ve': [
    {
      key: 'xbv-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Hướng dẫn xét điều kiện bảo vệ ĐATN (K1–K6)',
      quyens: [Quyen.DotQuanLy, Quyen.XetDieuKienChay],
      buoc: [
        'Bấm «Chạy xét điều kiện bảo vệ» để hệ thống đánh giá toàn bộ SV đã hoàn tất đọc duyệt dựa trên RuleSet (nợ TC K4, GPA K5, chứng chỉ GDQP/GDTC/Ngoại ngữ, TTTN K6).',
        'Kiểm tra danh sách Không đạt / Hoãn bảo vệ (hiển thị lý do từng tiêu chí K1–K6) trước khi Giáo vụ tiến hành xếp lịch.',
      ],
    },
  ],
  'cham-diem': [
    {
      key: 'cd-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Hướng dẫn tổng hợp, chốt điểm & sửa điểm sau chốt',
      quyens: [Quyen.DotQuanLy, Quyen.DiemChot],
      buoc: [
        'Chọn Hội đồng đang mở phiên để xem tiến độ nộp phiếu của Chủ tịch, Thư ký, Ủy viên và trạng thái Biên bản.',
        'Lưu ý kiểm tra các trường hợp chênh lệch điểm >= 2.0 giữa thành viên (cần Chủ tịch Hội đồng xác nhận trước khi chốt - E10).',
        'Khi mọi SV đã đủ phiếu và biên bản, bấm «Chốt điểm Hội đồng» để tính điểm tổng (0.4×QT + 0.6×HĐ), điểm chữ và cập nhật DAT / KHONG_DAT.',
        'Nếu giải quyết phúc khảo sau chốt (F06): dùng chức năng «Sửa điểm sau chốt» (số QĐ tự tăng nếu để trống, không đổi kết quả Đạt/Không đạt).',
      ],
    },
  ],
  'xet-tot-nghiep': [
    {
      key: 'xtn-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Hướng dẫn xét tốt nghiệp & hạ hạng (G01–G06)',
      quyens: [Quyen.DotQuanLy],
      buoc: [
        'Rà soát danh sách sinh viên Đạt ĐATN và đã hoàn tất bản cuối (HOAN_TAT).',
        'Hệ thống tự đánh giá G01–G06 (GPA tốt nghiệp, chứng chỉ ngoại ngữ/GDTC/GDQP, cảnh báo hạ 1 hạng bằng nếu học lại > 5% tín chỉ, kỷ luật từ Cảnh cáo hoặc vi phạm liêm chính G05).',
        'Chọn các hồ sơ cần đẩy xét tốt nghiệp và bấm «Đẩy xét đợt này», sau đó có thể xuất file Excel danh sách xét tốt nghiệp.',
      ],
    },
  ],
  'de-tai': [
    {
      key: 'dt-tbm',
      vaiTroNhan: 'Trưởng Bộ môn',
      tieuDe: 'Duyệt đề tài, Phân công GVHD/GVĐD & Xử lý đơn (B01–B11)',
      quyens: [Quyen.PhanCongQuanLy],
      buoc: [
        'Mục 1 «Đề tài chờ duyệt»: xem danh sách đề tài mới do GV hoặc SV (đã GV xác nhận) gửi lên và bấm Duyệt hoặc Từ chối.',
        'Mục 2 «Tải giảng viên trong đợt»: theo dõi số SV đang hướng dẫn/phản biện so với Quota tối đa của từng GV (có thể chọn từng đợt ở phía trên).',
        'Mục 3 «Phân công GVHD / GVĐD»: lọc «Chưa có GVHD», chọn GVHD (hiển thị đủ Mã – Họ tên và tải) và GVĐD (giảng viên phản biện), hoặc bấm «Gợi ý theo tải GV» rồi bấm «Xác nhận» (tích «Duyệt ngoại lệ quota» nếu vượt quota).',
        'Mục 4 «Đơn đổi GVHD / đổi đề tài»: xử lý đơn điều chỉnh (Số QĐ điều chỉnh tự tăng nếu để trống).',
      ],
    },
    {
      key: 'dt-gv',
      vaiTroNhan: 'Giảng viên',
      tieuDe: 'Đề xuất đề tài & Duyệt nguyện vọng Sinh viên',
      vaiTros: ['GiangVien'],
      buoc: [
        'Bấm «Đề xuất đề tài mới» (nhập tên, mô tả, loại đề tài; hệ thống kiểm tra trùng tên B10 với các đợt gần đây).',
        'Xác nhận hoặc từ chối các đề tài do Sinh viên tự đề xuất đích danh (B04) trước khi chuyển lên Trưởng Bộ môn duyệt.',
        'Kiểm tra danh sách Sinh viên đăng ký nguyện vọng vào đề tài của mình và bấm Đồng ý / Từ chối.',
      ],
    },
    {
      key: 'dt-sv',
      vaiTroNhan: 'Sinh viên',
      tieuDe: 'Đăng ký nguyện vọng, Tự đề xuất đề tài & Đơn điều chỉnh',
      quyens: [Quyen.HoSoCuaToi],
      buoc: [
        'Chọn tối đa 3 đề tài đã duyệt trong danh mục Bộ môn và gửi «Đăng ký nguyện vọng» (B05).',
        'Hoặc chọn «Tự đề xuất đề tài» (chọn GVHD đề nghị, nhập tên & mô tả đề tài B04) để giảng viên xác nhận.',
        'Sau khi có Quyết định giao ĐATN, nếu có lý do chính đáng cần đổi GVHD hoặc điều chỉnh tên đề tài (B08/B09), gửi đơn ở mục «Đơn xin điều chỉnh».',
      ],
    },
  ],
  'tien-do': [
    {
      key: 'td-sv',
      vaiTroNhan: 'Sinh viên',
      tieuDe: 'Nộp báo cáo 3 mốc & Xin gia hạn',
      quyens: [Quyen.HoSoCuaToi],
      buoc: [
        'Tải Phiếu giao nhiệm vụ do GVHD lập và theo dõi hạn chót của 3 mốc tiến độ (tuần 3–4, 8–9, 12–13).',
        'Tại từng mốc, đính kèm file báo cáo PDF và nhập % hoàn thành thực tế để gửi GVHD nhận xét.',
        'Nếu gặp sự cố khách quan, gửi đơn «Xin gia hạn» (C05) để GVHD xem xét hoặc đơn «Xin dừng» (C04) lên Bộ môn.',
      ],
    },
    {
      key: 'td-gv',
      vaiTroNhan: 'Giảng viên hướng dẫn',
      tieuDe: 'Lập phiếu giao nhiệm vụ & Chấm nhận xét 3 mốc',
      vaiTros: ['GiangVien'],
      buoc: [
        'Lập & lưu «Phiếu giao nhiệm vụ» (nội dung, yêu cầu sản phẩm) cho từng SV được phân công.',
        'Mở báo cáo từng mốc của SV, chấm điểm tham khảo và ghi nhận xét (Đồng hướng dẫn cũng có thể ghi nhận xét B11).',
        'Xem và duyệt đơn «Xin gia hạn» (kèm ngày hạn mới) do sinh viên gửi.',
      ],
    },
    {
      key: 'td-bm',
      vaiTroNhan: 'Trưởng Bộ môn / PĐT',
      tieuDe: 'Giám sát tiến độ & Cấu hình mốc',
      quyens: [Quyen.PhanCongQuanLy, Quyen.DotQuanLy],
      buoc: [
        'Tab «Mốc tiến độ»: Phòng ĐT thiết lập ngày hạn cho 3 mốc M1, M2, M3 của đợt.',
        'Tab «Bộ môn – theo dõi»: Trưởng Bộ môn theo dõi danh sách sinh viên chậm tiến độ / cảnh báo (C01–C02) và duyệt đơn «Xin dừng ĐATN» (T06).',
      ],
    },
  ],
  quyen: [
    {
      key: 'q-sv',
      vaiTroNhan: 'Sinh viên',
      tieuDe: 'Nộp quyển bảo vệ, Bản sửa gấp & Bản cuối',
      quyens: [Quyen.HoSoCuaToi],
      buoc: [
        'Đủ điều kiện mốc M3 và trước hạn nộp quyển: tải lên file PDF quyển ĐATN hoàn chỉnh để GVHD cho ý kiến và GVĐD đọc duyệt.',
        'Nếu GVĐD chọn «Yêu cầu sửa gấp» (D06–D08), chỉnh sửa và nộp lại «Bản sửa gấp» trước thời hạn ghi trên phản hồi.',
        'Sau khi bảo vệ Đạt, nộp «Bản cuối» chỉnh sửa theo góp ý của Hội đồng để GVHD xác nhận và Thư viện lưu trữ.',
      ],
    },
    {
      key: 'q-gv',
      vaiTroNhan: 'Giảng viên (GVHD & GVĐD)',
      tieuDe: 'Ý kiến GVHD, Đọc duyệt phản biện (GVĐD) & Xác nhận bản cuối',
      vaiTros: ['GiangVien'],
      buoc: [
        'Với vai trò GVHD: xem quyển SV đã nộp, cho «Ý kiến GVHD» (Đồng ý kèm điểm QT hoặc Không đồng ý) và xác nhận «Bản cuối» sau khi SV bảo vệ.',
        'Với vai trò GVĐD (Giảng viên đọc duyệt / phản biện): chọn «Đồng ý cho bảo vệ» (kèm điểm đọc duyệt), «Yêu cầu sửa gấp» (1 vòng duy nhất) hoặc «Không đồng ý».',
      ],
    },
    {
      key: 'q-bm',
      vaiTroNhan: 'Trưởng Bộ môn',
      tieuDe: 'Xử lý GVĐD trễ hạn & Đánh dấu Bản bảo vệ',
      quyens: [Quyen.PhanCongQuanLy],
      buoc: [
        'Kiểm tra danh sách quyển GVĐD chưa đọc quá hạn (D09) và thực hiện thay GVĐD nếu cần để kịp lịch bảo vệ.',
        'Đánh dấu phiên bản quyển đạt là «Bản bảo vệ» chính thức.',
      ],
    },
  ],
  'hoi-dong-cua-toi': [
    {
      key: 'hdct-gv',
      vaiTroNhan: 'Thành viên Hội đồng',
      tieuDe: 'Xác nhận trực tuyến, Chấm điểm & Lập biên bản Hội đồng',
      vaiTros: ['GiangVien', 'GiaoVu', 'LanhDaoKhoa'],
      buoc: [
        'Nếu Hội đồng tổ chức Trực tuyến (E08), bấm xác nhận đồng ý bảo vệ trực tuyến.',
        'Tại từng buổi bảo vệ của Hội đồng đã mở phiên: bấm «Phiếu điểm» để nhập điểm và nhận xét (tích cờ nếu SV không giải trình được F04), sau đó bấm «Nộp phiếu».',
        'Nếu bạn giữ vai trò Thư ký Hội đồng: có thể «Nhập hộ phiếu» cho thành viên vắng đột xuất (E11) và bấm «Lập biên bản» cho từng SV.',
        'Nếu bạn là Chủ tịch Hội đồng: kiểm tra và bấm «Xác nhận chênh lệch» (E10) khi các phiếu điểm lệch nhau >= 2.0 điểm.',
      ],
    },
  ],
  'lich-cua-toi': [
    {
      key: 'lct-all',
      vaiTroNhan: 'Sinh viên / Giảng viên',
      tieuDe: 'Theo dõi lịch bảo vệ & Nộp minh chứng xin hoãn',
      buoc: [
        'Giảng viên xem danh sách tất cả lịch Hội đồng mình làm thành viên (ngày, ca, phòng, MSSV).',
        'Sinh viên xem thời gian & phòng bảo vệ của mình; nếu gặp sự cố bất khả kháng cần hoãn (E06), bấm «Nộp minh chứng vắng» kèm file PDF giấy xác nhận để Phòng ĐT xem xét.',
      ],
    },
  ],
  'ho-so-sv': [
    {
      key: 'hs-sv',
      vaiTroNhan: 'Sinh viên',
      tieuDe: 'Xem bảng điểm, Tự kiểm tra điều kiện & Gửi đơn từ',
      quyens: [Quyen.HoSoCuaToi],
      buoc: [
        'Xem toàn bộ điểm học phần từng học kỳ, GPA tích lũy hệ 10/hệ 4 và bảng giải trình chi tiết các tiêu chí làm ĐATN (G1–G3) và bảo vệ (K1–K6).',
        'Theo dõi «Hồ sơ theo từng đợt» và mở «Dòng thời gian» để xem lịch sử trạng thái và lý do xét.',
        'Nếu kết quả xét giao chưa chính xác hoặc thiếu môn, bấm «Gửi khiếu nại» kèm minh chứng; nếu cần bảo lưu/nghỉ tạm thời hoặc đăng ký làm lại vào đợt mới mở, dùng các nút thao tác ngay trên thẻ đợt.',
      ],
    },
  ],
  'thu-vien': [
    {
      key: 'tv-all',
      vaiTroNhan: 'Thư viện',
      tieuDe: 'Kiểm tra và Tiếp nhận bản cuối lưu trữ',
      quyens: [Quyen.ThuVienTiepNhan],
      buoc: [
        'Xem danh sách quyển Bản cuối sinh viên đã nộp sau bảo vệ.',
        'Đảm bảo cột xác nhận của GVHD hiển thị «Đã đồng ý», bấm tải file để kiểm tra quy cách nộp lưu chiểu, rồi bấm «Tiếp nhận» để hoàn tất hồ sơ cho sinh viên.',
      ],
    },
  ],
  'quan-ly-pdt': [
    {
      key: 'qlp-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Hướng dẫn khu Quản lý Phòng Đào tạo',
      quyens: [Quyen.DotQuanLy],
      buoc: [
        'Hộp đơn chờ xử lý: xem và duyệt đơn xin tạm dừng (T05) hoặc đơn phúc khảo điểm (F05 – sau khi xử lý xong có thể sửa điểm ở màn hình Chấm điểm F06).',
        'Hồ sơ liêm chính: theo dõi danh sách sinh viên có tỉ lệ đạo văn vượt ngưỡng hoặc mở hậu kiểm sau tốt nghiệp (G06), đính kèm minh chứng và ra kết luận vi phạm.',
        'Quyết định: tạo nháp (số QĐ tự tăng nếu để trống), gắn đối tượng tác động, tải bản scan PDF và bấm «Ban hành» để khóa dữ liệu; cần sửa sau ban hành hãy dùng «Tạo quyết định điều chỉnh».',
      ],
    },
  ],
  'lich-hoc-ky': [
    {
      key: 'lhk-pdt',
      vaiTroNhan: 'Phòng Đào tạo',
      tieuDe: 'Khai báo Lịch học kỳ (Hạn hoãn bảo vệ D01)',
      quyens: [Quyen.LichHocKyQuanLy],
      buoc: [
        'Nhập Năm học, Học kỳ (1, 2, 3), Ngày bắt đầu và Ngày kết thúc của học kỳ hiện tại và học kỳ liền kề.',
        'Phải có Ngày kết thúc học kỳ liền kề của cơ sở trước khi Phòng ĐT bấm «Mở đợt mới» cho học kỳ đó.',
      ],
    },
  ],
  'quan-tri': [
    {
      key: 'qt-admin',
      vaiTroNhan: 'Quản trị hệ thống',
      tieuDe: 'Hướng dẫn thiết lập & vận hành hệ thống',
      quyens: [
        Quyen.TaiKhoanQuanLy,
        Quyen.RuleSetQuanLy,
        Quyen.DanhMucQuanLy,
        Quyen.HeThongChuyenVaiTro,
      ],
      buoc: [
        'Danh mục: khai báo và cập nhật Cơ sở, Khoa, Bộ môn, Giảng viên (quota 5–10 SV/đợt), CTĐT, Học phần (để trống Mã để tự tăng).',
        'RuleSet & tham số: tạo/sửa phiên bản quy chế (RS001…), gán khoảng khóa áp dụng và cấu hình tham số đạo văn / Bộ môn.',
        'Import đồng bộ: nhập CSV danh sách sinh viên và bảng điểm theo mẫu quy chuẩn.',
        'Tài khoản & Chuyển vai trò: tạo tài khoản, gán vai trò đúng phạm vi (Cơ sở/Khoa/BM), hoặc dùng «Chuyển vai trò» / Ctrl+K để tạm đóng vai từng actor kiểm thử trực tiếp.',
      ],
    },
  ],
  'tai-khoan': [
    {
      key: 'tk-all',
      vaiTroNhan: 'Tất cả người dùng',
      tieuDe: 'Quản lý tài khoản & Tùy chọn hướng dẫn',
      buoc: [
        'Cập nhật địa chỉ Email liên hệ để nhận thông báo tiến độ, duyệt đơn và lịch bảo vệ qua hệ thống.',
        'Đổi mật khẩu định kỳ (tối thiểu 6 ký tự) và xem danh sách Vai trò + Phạm vi dữ liệu được phân công.',
        'Bật hoặc tắt công tắc «Hiển thị ghi chú hướng dẫn trên các trang» để ẩn các hộp hướng dẫn khi đã quen thao tác hoặc bật lại bất cứ lúc nào.',
      ],
    },
  ],
};
