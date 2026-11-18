using Upm.Domain.Enums;

namespace Upm.Infrastructure.Persistence.Seed.Demo;

/// <summary>Một bộ môn tham gia đề tài demo: tài khoản Trưởng BM duyệt đề tài và GV hướng dẫn (GVHD).</summary>
internal sealed record BoMonDemo(string MaBM, string TaiKhoanTBM, string MaGVHD);

/// <summary>Thành viên hội đồng demo: mã GV (cũng là tên đăng nhập) và chức danh.</summary>
internal sealed record ThanhVienDemo(string MaGV, ChucDanhHoiDong ChucDanh);

/// <summary>
/// Một cơ sở: tài khoản PĐT, GVĐD dùng chung, các bộ môn làm đề tài, hai hội đồng bảo vệ
/// (HĐ-A chấm và chốt; HĐ-B chấm nhưng chưa chốt). Thành viên không là GVHD của SV trong hội đồng.
/// </summary>
internal sealed record CoSoDemo(string Ma, string TaiKhoanPdt, string MaGVDD, IReadOnlyList<BoMonDemo> BoMon,
    IReadOnlyList<ThanhVienDemo> HoiDongA, IReadOnlyList<ThanhVienDemo> HoiDongB)
{
    public static readonly IReadOnlyList<CoSoDemo> TatCa =
    [
        new("HN", "pdt.hn", "GV003",
        [
            new BoMonDemo("CAU", "tbm.cau.hn", "GV001"),
            new BoMonDemo("DUONG", "tbm.duong.hn", "GV002"),
        ],
        [new ThanhVienDemo("GV003", ChucDanhHoiDong.ChuTich), new ThanhVienDemo("GV007", ChucDanhHoiDong.ThuKy), new ThanhVienDemo("GV008", ChucDanhHoiDong.UyVien)],
        [new ThanhVienDemo("GV008", ChucDanhHoiDong.ChuTich), new ThanhVienDemo("GV003", ChucDanhHoiDong.ThuKy), new ThanhVienDemo("GV007", ChucDanhHoiDong.UyVien)]),
        new("HCM", "pdt.hcm", "GV005",
        [
            new BoMonDemo("CAU", "tbm.cau.hcm", "GV004"),
        ],
        [new ThanhVienDemo("GV005", ChucDanhHoiDong.ChuTich), new ThanhVienDemo("GV009", ChucDanhHoiDong.ThuKy), new ThanhVienDemo("GV010", ChucDanhHoiDong.UyVien)],
        [new ThanhVienDemo("GV009", ChucDanhHoiDong.ChuTich), new ThanhVienDemo("GV005", ChucDanhHoiDong.ThuKy), new ThanhVienDemo("GV010", ChucDanhHoiDong.UyVien)]),
    ];

    /// <summary>GV thêm cho bộ demo (ngoài danh mục seed): thành viên hội đồng không phải GVHD.</summary>
    internal static readonly IReadOnlyList<(string MaGV, string HoTen, string Co, string MaKhoa, string MaBM, int Quota)> GiangVienBoSung =
    [
        ("GV007", "ThS Đinh Văn Hòa", "HN", "KT", "KTXD", 8),
        ("GV008", "TS Vũ Quang Huy", "HN", "KT", "QTKD", 8),
        ("GV009", "ThS Trương Mỹ Linh", "HCM", "KT", "QTKD", 8),
        ("GV010", "TS Phan Đức Thắng", "HCM", "CT", "CAU", 8),
    ];
}

/// <summary>Sinh viên demo đã có mã và kịch bản (trạng thái đích khi bộ demo kết thúc).</summary>
internal sealed record SVDemo(string MaSV, long SinhVienId, KichBanDemo KichBan);

/// <summary>Các kịch bản đầu đợt; trạng thái sau bảo vệ được đi tiếp ở các bước sau của bộ demo.</summary>
internal enum KichBanDemo
{
    /// <summary>Thêm sau khi đã xét giao: còn CHO_XET.</summary>
    ChoXet,

    /// <summary>Nợ &gt; 10 TC: KHONG_DU_DK (T01).</summary>
    KhongDuDk,

    /// <summary>Đã có QĐ giao nhưng job T04 chưa chạy: còn DA_GIAO.</summary>
    DaGiao,

    /// <summary>Đủ điều kiện, đã qua T04: DANG_THUC_HIEN.</summary>
    DangThucHien,
}

internal static class KichBanDemoRules
{
    /// <summary>Kịch bản của SV thứ <paramref name="i"/> (0-based) trong cơ sở: 20 SV mỗi cơ sở.</summary>
    public static KichBanDemo Cua(int i) => i switch
    {
        0 or 1 => KichBanDemo.KhongDuDk,
        2 => KichBanDemo.DaGiao,
        19 => KichBanDemo.ChoXet,
        _ => KichBanDemo.DangThucHien,
    };

    /// <summary>SV thứ i chưa học TTTN (K6 ✘ khi xét bảo vệ → HOAN_BAO_VE). Chỉ áp dụng cho SV đang thực hiện.</summary>
    public static bool ChuaTTTN(int i) => i == 6;

    /// <summary>SV thứ i có GPA thấp (~1,5 &lt; 1,90): đủ điều kiện giao nhưng K5 ✘ khi xét bảo vệ → HOAN_BAO_VE.</summary>
    public static bool GpaThap(int i) => i == 7;

    /// <summary>Điểm học phần theo kịch bản: KhongDuDk nợ KTH104 + KTH105 + KTH106 = 11 TC; còn lại đạt.</summary>
    public static bool NoHocPhan(KichBanDemo kb, string maHP) =>
        kb == KichBanDemo.KhongDuDk && maHP is "KTH104" or "KTH105" or "KTH106";
}
