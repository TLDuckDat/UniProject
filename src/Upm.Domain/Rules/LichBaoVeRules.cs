using Upm.Domain.Common;

namespace Upm.Domain.Rules;

/// <summary>Một buổi bảo vệ của một Hội đồng tại một phòng, một ngày, một ca (dùng để kiểm trùng lịch).</summary>
public sealed record SlotBaoVe(long HoiDongId, long PhongBaoVeId, DateOnly Ngay, byte Ca, IReadOnlyCollection<long> GiangVienIds);

/// <summary>SV đủ điều kiện xếp lịch (DUOC_BAO_VE, chưa có lịch) và bộ môn của GVHD (để ưu tiên đúng Hội đồng).</summary>
public sealed record SVChoXepLich(long SVTrongDotId, string MaSV, long? BoMonGVHDId);

/// <summary>Hội đồng đã có QĐ: bộ môn của Chủ tịch (để ưu tiên) và danh sách giảng viên còn hiệu lực (để kiểm trùng GV).</summary>
public sealed record HoiDongChoXepLich(long HoiDongId, long? BoMonId, IReadOnlyCollection<long> GiangVienIds);

/// <summary>Cấu hình gợi ý: số ngày bắt đầu từ, số ca mỗi ngày, số SV mỗi ca của một Hội đồng (do Giáo vụ nhập).</summary>
public sealed record CauHinhLichBaoVe(DateOnly NgayBatDau, int SoNgay, byte SoCaMoiNgay, int SoSVMoiCa)
{
    public void KiemTra()
    {
        if (SoNgay < 1 || SoCaMoiNgay < 1 || SoSVMoiCa < 1)
            throw new DomainException("UPM_LICH_CAU_HINH_KHONG_HOP_LE", "Số ngày, số ca và số SV mỗi ca phải lớn hơn 0.");
    }
}

/// <summary>Một dòng lịch đã xếp (gợi ý hoặc đã lưu).</summary>
public sealed record SuatBaoVe(long HoiDongId, long SVTrongDotId, long PhongBaoVeId, DateOnly Ngay, byte Ca, int ThuTu);

/// <summary>
/// Lịch bảo vệ (UC-4 · Xếp lịch, Phần 11.4): E05 kiểm trùng lịch và gợi ý xếp theo bộ môn.
/// </summary>
public static class LichBaoVeRules
{
    /// <summary>
    /// E05: một Hội đồng KHÔNG được trùng phòng hoặc trùng giảng viên với Hội đồng khác cùng ngày và cùng ca.
    /// Cùng một Hội đồng dùng nhiều buổi trong cùng ca (cùng phòng) được phép – đó là các SV của một buổi.
    /// </summary>
    public static KetQuaLuat KiemTraTrungLich(SlotBaoVe moi, IEnumerable<SlotBaoVe> dangCo)
    {
        ArgumentNullException.ThrowIfNull(moi);
        ArgumentNullException.ThrowIfNull(dangCo);

        var cungCa = dangCo.Where(x => x.Ngay == moi.Ngay && x.Ca == moi.Ca && x.HoiDongId != moi.HoiDongId).ToList();
        var loi = new List<string>();
        if (cungCa.Any(x => x.PhongBaoVeId == moi.PhongBaoVeId))
            loi.Add("trùng phòng với Hội đồng khác");
        var gvTrung = cungCa.Where(x => x.GiangVienIds.Intersect(moi.GiangVienIds).Any()).Select(x => x.HoiDongId).Distinct().ToList();
        if (gvTrung.Count > 0)
            loi.Add("có giảng viên đang ở Hội đồng khác cùng ca");

        return loi.Count == 0
            ? KetQuaLuat.Qua(MaLuat.TrungLich, "Không trùng phòng, không trùng giảng viên trong ca.")
            : KetQuaLuat.KhongQua(MaLuat.TrungLich, "Trùng lịch: " + string.Join("; ", loi) + ".", "E05");
    }

    /// <summary>
    /// Gợi ý xếp lịch tham lam, có thể lặp lại (không lưu): SV được xếp theo thứ tự (bộ môn GVHD, MSSV). Mỗi SV ưu tiên
    /// Hội đồng cùng bộ môn với GVHD, rồi Hội đồng ít SV nhất. Slot = (ngày, ca) đầu tiên còn chỗ, không trùng phòng và
    /// không trùng giảng viên với Hội đồng khác. SV không tìm được slot thì KHÔNG nằm trong kết quả.
    /// </summary>
    public static IReadOnlyList<SuatBaoVe> GoiYXep(IReadOnlyList<SVChoXepLich> svs, IReadOnlyList<HoiDongChoXepLich> hoiDongs,
        IReadOnlyList<long> phongIds, CauHinhLichBaoVe cauHinh)
    {
        ArgumentNullException.ThrowIfNull(svs);
        ArgumentNullException.ThrowIfNull(hoiDongs);
        ArgumentNullException.ThrowIfNull(phongIds);
        ArgumentNullException.ThrowIfNull(cauHinh);
        cauHinh.KiemTra();

        var cacSlot = new List<(DateOnly Ngay, byte Ca)>();
        for (var i = 0; i < cauHinh.SoNgay; i++)
        {
            for (byte ca = 1; ca <= cauHinh.SoCaMoiNgay; ca++) cacSlot.Add((cauHinh.NgayBatDau.AddDays(i), ca));
        }

        var suatTheoSlot = new Dictionary<(DateOnly, byte), List<SlotBaoVe>>();
        var soSVTheoHD = hoiDongs.ToDictionary(x => x.HoiDongId, _ => 0);
        var soSVTheoBuoi = new Dictionary<(long HD, DateOnly Ngay, byte Ca), int>();
        var ketQua = new List<SuatBaoVe>();
        var thuTuTheoBuoi = new Dictionary<(long HD, DateOnly Ngay, byte Ca), int>();

        foreach (var sv in svs.OrderBy(x => x.BoMonGVHDId ?? long.MaxValue).ThenBy(x => x.MaSV, StringComparer.Ordinal))
        {
            var ung = hoiDongs
                .OrderBy(h => h.BoMonId is not null && h.BoMonId == sv.BoMonGVHDId ? 0 : 1)
                .ThenBy(h => soSVTheoHD[h.HoiDongId])
                .ThenBy(h => h.HoiDongId);

            foreach (var hd in ung)
            {
                var suat = TimSlotChoHoiDong(hd, cacSlot, suatTheoSlot, soSVTheoBuoi, phongIds, cauHinh.SoSVMoiCa);
                if (suat is null) continue;

                var buoi = (hd.HoiDongId, suat.Value.Ngay, suat.Value.Ca);
                soSVTheoBuoi[buoi] = soSVTheoBuoi.GetValueOrDefault(buoi) + 1;
                var thuTu = thuTuTheoBuoi.GetValueOrDefault(buoi) + 1;
                thuTuTheoBuoi[buoi] = thuTu;
                soSVTheoHD[hd.HoiDongId]++;
                ketQua.Add(new SuatBaoVe(hd.HoiDongId, sv.SVTrongDotId, suat.Value.Phong, suat.Value.Ngay, suat.Value.Ca, thuTu));

                var slotKey = (suat.Value.Ngay, suat.Value.Ca);
                if (!suatTheoSlot.TryGetValue(slotKey, out var dsSlot))
                {
                    dsSlot = new List<SlotBaoVe>();
                    suatTheoSlot[slotKey] = dsSlot;
                }
                if (!dsSlot.Any(x => x.HoiDongId == hd.HoiDongId))
                    dsSlot.Add(new SlotBaoVe(hd.HoiDongId, suat.Value.Phong, suat.Value.Ngay, suat.Value.Ca, hd.GiangVienIds));
                break;
            }
        }
        return ketQua;
    }

    /// <summary>Tìm (ngày, ca, phòng) đầu tiên cho một Hội đồng: còn chỗ trong buổi đang có, hoặc mở buổi mới hợp lệ E05.</summary>
    private static (DateOnly Ngay, byte Ca, long Phong)? TimSlotChoHoiDong(HoiDongChoXepLich hd,
        IReadOnlyList<(DateOnly Ngay, byte Ca)> cacSlot, Dictionary<(DateOnly, byte), List<SlotBaoVe>> suatTheoSlot,
        Dictionary<(long HD, DateOnly Ngay, byte Ca), int> soSVTheoBuoi, IReadOnlyList<long> phongIds, int soSVMoiCa)
    {
        foreach (var (ngay, ca) in cacSlot)
        {
            var dangCo = suatTheoSlot.TryGetValue((ngay, ca), out var ds) ? ds : new List<SlotBaoVe>();
            var daCo = soSVTheoBuoi.GetValueOrDefault((hd.HoiDongId, ngay, ca));
            if (daCo > 0)
            {
                // Hội đồng đã có buổi trong ca này: lấp tiếp đến khi đủ SoSVMoiCa, cùng phòng.
                if (daCo < soSVMoiCa)
                {
                    var buoi = dangCo.Single(x => x.HoiDongId == hd.HoiDongId);
                    return (ngay, ca, buoi.PhongBaoVeId);
                }
                continue;
            }

            foreach (var phong in phongIds)
            {
                var moi = new SlotBaoVe(hd.HoiDongId, phong, ngay, ca, hd.GiangVienIds);
                if (!KiemTraTrungLich(moi, dangCo).Dat) continue;
                return (ngay, ca, phong);
            }
        }
        return null;
    }
}
