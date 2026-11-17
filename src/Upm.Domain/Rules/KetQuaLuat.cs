namespace Upm.Domain.Rules;

/// <summary>
/// Hình dạng chung của mọi kết quả luật (yêu cầu Phần 4 mục 8): UI hiển thị trực tiếp, và lưu vào snapshot
/// (<c>XetDieuKien</c>, <c>XetDieuKienChiTiet</c>, <c>DiemDATN</c>) để giải trình khiếu nại.
/// </summary>
public interface IKetQuaLuat
{
    /// <summary>Mã luật: G1–G3, K1–K6, DIEM_DATN… (xem <see cref="MaLuat"/>).</summary>
    string MaLuat { get; }

    /// <summary>Luật có được thỏa không.</summary>
    bool Dat { get; }

    /// <summary>Giải thích tiếng Việt có dấu, hiển thị cho người dùng.</summary>
    string LyDo { get; }

    /// <summary>Mã ngoại lệ trong đặc tả mục 10 (A01…G06) ứng với tình huống, nếu có.</summary>
    string? MaNgoaiLe { get; }
}

/// <summary>Kết quả của một luật đơn (một dòng G1, K4…).</summary>
public sealed record KetQuaLuat(string MaLuat, bool Dat, string LyDo, string? MaNgoaiLe = null) : IKetQuaLuat
{
    public static KetQuaLuat Qua(string maLuat, string lyDo, string? maNgoaiLe = null) =>
        new(maLuat, true, lyDo, maNgoaiLe);

    public static KetQuaLuat KhongQua(string maLuat, string lyDo, string? maNgoaiLe = null) =>
        new(maLuat, false, lyDo, maNgoaiLe);
}

/// <summary>Mã luật dùng trong <see cref="IKetQuaLuat.MaLuat"/>.</summary>
public static class MaLuat
{
    public const string RuleSetTheoKhoa = "RULESET_THEO_KHOA";
    public const string TCChuaTichLuy = "TC_CHUA_TICH_LUY";
    public const string DuaVaoDot = "DUA_VAO_DOT";

    public const string DeTaiSoSV = "DE_TAI_SO_SV";
    public const string DeTaiTrung = "DE_TAI_TRUNG";
    public const string PhanCongQuota = "PHAN_CONG_QUOTA";
    public const string PhanCongGVDD = "PHAN_CONG_GVDD";
    public const string PhanCongXungDot = "PHAN_CONG_XUNG_DOT";
    public const string PhanCongNgoaiTruong = "PHAN_CONG_NGOAI_TRUONG";
    public const string HanDoiDeTai = "HAN_DOI_DE_TAI";

    public const string TienDoCamKetAI = "TIEN_DO_CAM_KET_AI";
    public const string TienDoGiaHan = "TIEN_DO_GIA_HAN";

    public const string QuyenYKienGVHD = "QUYEN_Y_KIEN_GVHD";
    public const string QuyenDocDuyet = "QUYEN_DOC_DUYET";
    public const string QuyenHanNop = "QUYEN_HAN_NOP";
    public const string QuyenDaoVan = "QUYEN_DAO_VAN";
    public const string QuyenBanBaoVe = "QUYEN_BAN_BAO_VE";

    public const string XetGiao = "XET_GIAO";
    public const string G1 = "G1";
    public const string G2 = "G2";
    public const string G3 = "G3";

    public const string XetBaoVe = "XET_BAO_VE";
    public const string K1 = "K1";
    public const string K2 = "K2";
    public const string K3 = "K3";
    public const string K4 = "K4";
    public const string K5 = "K5";
    public const string K6 = "K6";
    public const string SuaGap = "K3_SUA_GAP";
    public const string HetHanHoan = "HET_HAN_HOAN_BAO_VE";

    public const string DiemDATN = "DIEM_DATN";
    public const string MoPhien = "MO_PHIEN";
    public const string ChotDiem = "CHOT_DIEM";
    public const string SoThanhVien = "SO_THANH_VIEN";
    public const string Quorum = "QUORUM";
    public const string DuPhieu = "DU_PHIEU";
    public const string TrucTuyen = "TRUC_TUYEN";
    public const string ChenhLech = "CHENH_LECH";
    public const string TrungLich = "TRUNG_LICH";

    public const string GpaTotNghiep = "GPA_TOT_NGHIEP";
    public const string HaHang = "HA_HANG";
    /// <summary>G01 (13.2): đẩy xét tốt nghiệp cần bản cuối đã được Thư viện tiếp nhận (tham số RuleSet.ChanXetKhiThieuBanCuoi).</summary>
    public const string BanCuoi = "BAN_CUOI_G01";
}

/// <summary>Kết quả gồm nhiều luật con (mở phiên, chốt điểm…). <see cref="Dat"/> khi mọi luật con đạt.</summary>
public sealed record KetQuaTongHop(string MaLuat, IReadOnlyList<KetQuaLuat> CacLuat) : IKetQuaLuat
{
    public bool Dat => CacLuat.All(l => l.Dat);

    public string LyDo => Dat
        ? "Đạt tất cả điều kiện."
        : string.Join(" ", CacLuat.Where(l => !l.Dat).Select(l => l.LyDo));

    public string? MaNgoaiLe => CacLuat.FirstOrDefault(l => !l.Dat)?.MaNgoaiLe;
}
