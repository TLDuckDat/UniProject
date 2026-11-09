using Upm.Domain.Enums;

namespace Upm.Domain.Rules;

/// <summary>
/// Luật thành phần và cấu hình Hội đồng (UC-4, Phần 11.3): E01 số thành viên + cơ cấu, E08 cấu hình bảo vệ trực tuyến.
/// Ngưỡng số thành viên lấy từ <see cref="ThamSoQuyChe"/> (RuleSet), không hard-code.
/// </summary>
public static class HoiDongRules
{
    /// <summary>
    /// E01 (chặn khi tạo / ghi nhận QĐ): số thành viên trong [Min, Max] của RuleSet; đúng 1 Chủ tịch, đúng 1 Thư ký,
    /// còn lại là Ủy viên; không trùng giảng viên. Chỉ tính các thành viên còn hiệu lực (chưa bị thay thế).
    /// </summary>
    public static KetQuaLuat KiemTraThanhPhan(IReadOnlyList<(long GiangVienId, ChucDanhHoiDong ChucDanh)> thanhVien, ThamSoQuyChe ruleSet)
    {
        ArgumentNullException.ThrowIfNull(thanhVien);
        ArgumentNullException.ThrowIfNull(ruleSet);

        var n = thanhVien.Count;
        var loi = new List<string>();
        if (n < ruleSet.MinTVHoiDong || n > ruleSet.MaxTVHoiDong)
            loi.Add($"Hội đồng {n} thành viên, phải từ {ruleSet.MinTVHoiDong} đến {ruleSet.MaxTVHoiDong}");
        if (thanhVien.Count(x => x.ChucDanh == ChucDanhHoiDong.ChuTich) != 1)
            loi.Add("cần đúng 1 Chủ tịch");
        if (thanhVien.Count(x => x.ChucDanh == ChucDanhHoiDong.ThuKy) != 1)
            loi.Add("cần đúng 1 Thư ký");
        if (thanhVien.Select(x => x.GiangVienId).Distinct().Count() != n)
            loi.Add("có giảng viên xuất hiện nhiều lần");

        return loi.Count == 0
            ? KetQuaLuat.Qua(MaLuat.SoThanhVien, $"Hội đồng {n} thành viên, đủ cơ cấu Chủ tịch – Thư ký – Ủy viên.")
            : KetQuaLuat.KhongQua(MaLuat.SoThanhVien, "Thành phần Hội đồng chưa hợp lệ: " + string.Join("; ", loi) + ".", "E01");
    }

    /// <summary>
    /// E08 (cấu hình, không chặn lưu): bảo vệ trực tuyến cần ≥ 3 thành viên, tất cả đồng ý hình thức trực tuyến và có link ghi hình.
    /// Thiếu → HĐ vẫn lưu được nhưng bị chặn chốt điểm (xem <see cref="TinhDiemDATN.KiemTraChotDiem"/>).
    /// </summary>
    public static KetQuaLuat KiemTraCauHinhTrucTuyen(HinhThucBaoVe hinhThuc, string? linkGhiHinh, IReadOnlyList<bool?> dongYTrucTuyen)
    {
        ArgumentNullException.ThrowIfNull(dongYTrucTuyen);
        if (hinhThuc != HinhThucBaoVe.TrucTuyen)
            return KetQuaLuat.Qua(MaLuat.TrucTuyen, "Hình thức trực tiếp: không áp dụng E08.");

        var loi = new List<string>();
        if (dongYTrucTuyen.Count < 3)
            loi.Add($"chỉ có {dongYTrucTuyen.Count} thành viên (cần ≥ 3)");
        var chuaDongY = dongYTrucTuyen.Count(x => x != true);
        if (chuaDongY > 0)
            loi.Add($"{chuaDongY} thành viên chưa đồng ý hình thức trực tuyến");
        if (string.IsNullOrWhiteSpace(linkGhiHinh))
            loi.Add("chưa có link ghi hình");

        return loi.Count == 0
            ? KetQuaLuat.Qua(MaLuat.TrucTuyen, "Cấu hình bảo vệ trực tuyến hợp lệ.")
            : KetQuaLuat.KhongQua(MaLuat.TrucTuyen, "Cấu hình bảo vệ trực tuyến chưa đủ: " + string.Join("; ", loi) + ".", "E08");
    }
}
