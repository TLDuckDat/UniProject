using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Upm.Domain.Rules;

/// <summary>
/// Băm dữ liệu đầu vào xét bảo vệ đã CHUẨN HÓA (SHA-256, hex chữ thường 64 ký tự). Hai lượt xét có cùng InputHash
/// cho cùng kết luận → job hằng ngày không cần ghi snapshot mới (Phần 11, nợ snapshot trùng).
/// Thành phần: học phần CTĐT + TC + tính điểm, từng lần học (điểm hệ 4, trạng thái), GPA chính thức và GPA tính lại,
/// kỷ luật (kèm cờ "đang hiệu lực tại ngày xét" để việc hết/bắt đầu hiệu lực theo ngày không bị bỏ sót), TTTN,
/// kỳ cuối kế hoạch, ý kiến GVHD, kết quả đọc duyệt GVĐD, RuleVersion.
/// </summary>
public static class XetBaoVeDauVaoHash
{
    public static string Tinh(HoSoXetBaoVe hoSo, IEnumerable<LanHocDiem> lanHoc, string ruleVersion,
        decimal? gpaChinhThuc, decimal gpaTinhLai, DateOnly ngayXet)
    {
        ArgumentNullException.ThrowIfNull(hoSo);
        ArgumentNullException.ThrowIfNull(lanHoc);
        ArgumentException.ThrowIfNullOrWhiteSpace(ruleVersion);

        var sb = new StringBuilder();
        void Dong(string khoa, string giaTri) => sb.Append(khoa).Append('=').Append(giaTri).Append('\n');

        Dong("rv", ruleVersion);
        Dong("gpaChinhThuc", gpaChinhThuc is { } g ? LamTron.Gpa(g).ToString("0.00", CultureInfo.InvariantCulture) : "-");
        Dong("gpaTinhLai", LamTron.Gpa(gpaTinhLai).ToString("0.00", CultureInfo.InvariantCulture));
        Dong("kyCuoi", $"{hoSo.HocTap.KyCuoiKeHoach.NamHoc}.{hoSo.HocTap.KyCuoiKeHoach.Ky}");
        Dong("tttn", TinhTCChuaTichLuy.DaDatTTTN(hoSo.HocTap) ? "1" : "0");
        Dong("gvhdDongY", hoSo.GVHDDongY ? "1" : "0");
        Dong("ketQuaGVDD", hoSo.KetQuaGVDD.ToString());
        Dong("daHetVongSuaGap", hoSo.DaHetVongSuaGap ? "1" : "0");

        foreach (var hp in hoSo.HocTap.HocPhanCTDT.OrderBy(x => x.HocPhanId))
        {
            Dong("hp", $"{hp.HocPhanId}|{hp.SoTC}|{hp.Loai}|{(hp.TinhDiem ? 1 : 0)}|{(hp.LaHPThayTheDATN ? 1 : 0)}");
        }

        foreach (var d in lanHoc.OrderBy(x => x.HocPhanId).ThenBy(x => x.LanHoc))
        {
            Dong("diem", $"{d.HocPhanId}|{d.LanHoc}|{d.Diem4.ToString("0.00", CultureInfo.InvariantCulture)}|{d.SoTC}|{d.TrangThai}|{(d.TinhDiem ? 1 : 0)}");
        }

        foreach (var ky in hoSo.KyLuat
                     .OrderBy(x => x.TuNgay).ThenBy(x => x.Muc))
        {
            Dong("kyLuat", $"{ky.Muc}|{ky.TuNgay:yyyy-MM-dd}|{ky.DenNgay:yyyy-MM-dd}|{(ky.DinhChiHocTap ? 1 : 0)}|{(ky.TruyCuuHinhSu ? 1 : 0)}|{(ky.HieuLucTai(ngayXet) ? 1 : 0)}");
        }

        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString()));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
