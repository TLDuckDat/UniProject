using Microsoft.EntityFrameworkCore;

namespace Upm.Infrastructure.Common;

/// <summary>
/// Sinh mã tự tăng thân thiện (VD: HD001, QD001, DOT001, GV015) từ danh sách mã hiện có.
/// Chỉ quét các mã dạng <c>{prefix}{số}</c> (hoặc <c>{prefix}-{số}</c>) để lấy số lớn nhất + 1, tránh trùng lặp.
/// </summary>
internal static class MaTuTangHelper
{
    public static async Task<string> SinhMaTiepTheoAsync(
        IQueryable<string> maHienCoQuery,
        string prefix,
        int doDaiSo = 3,
        CancellationToken ct = default)
    {
        var danhSach = await maHienCoQuery
            .Where(m => m.StartsWith(prefix))
            .ToListAsync(ct);

        return SinhTuDanhSach(danhSach, prefix, doDaiSo);
    }

    public static string SinhTuDanhSach(
        IEnumerable<string> maHienCo,
        string prefix,
        int doDaiSo = 3)
    {
        var tapHienCo = new HashSet<string>(maHienCo, StringComparer.OrdinalIgnoreCase);
        var max = 0;

        foreach (var ma in tapHienCo)
        {
            if (!ma.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            var phanSo = ma[prefix.Length..].TrimStart('-');
            if (phanSo.Length > 0 && phanSo.All(char.IsAsciiDigit) && int.TryParse(phanSo, out var so) && so > max)
            {
                max = so;
            }
        }

        var stt = max + 1;
        string ungVien;
        do
        {
            ungVien = $"{prefix}{stt.ToString(System.Globalization.CultureInfo.InvariantCulture).PadLeft(doDaiSo, '0')}";
            stt++;
        }
        while (tapHienCo.Contains(ungVien));

        return ungVien;
    }
}
