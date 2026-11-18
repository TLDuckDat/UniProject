using Upm.Domain.Enums;

namespace Upm.Domain.Rules;

/// <summary>
/// Khung đơn tổng quát (Phần 13.4): hạn xử lý và khớp vai trò duyệt theo cấu hình loại đơn. Hàm thuần;
/// phạm vi dữ liệu (bộ môn, cơ sở) do Infrastructure kiểm qua IScopeFilter.
/// </summary>
public static class DonTuTongQuatRules
{
    /// <summary>Hạn xử lý = ngày gửi + số ngày cấu hình. Số ngày phải dương.</summary>
    public static DateOnly HanXuLy(DateOnly ngayGui, int soNgayXuLy)
    {
        if (soNgayXuLy <= 0) throw new ArgumentOutOfRangeException(nameof(soNgayXuLy), "Số ngày xử lý phải lớn hơn 0.");
        return ngayGui.AddDays(soNgayXuLy);
    }

    /// <summary>Người xử lý phải đúng vai trò được cấu hình cho loại đơn.</summary>
    public static bool VaiTroKhopCauHinh(VaiTroDuyetDon cauHinh, bool laGVHD, bool laTruongBM, bool laPhongDT) => cauHinh switch
    {
        VaiTroDuyetDon.GVHD => laGVHD,
        VaiTroDuyetDon.TruongBoMon => laTruongBM,
        VaiTroDuyetDon.PhongDaoTao => laPhongDT,
        _ => false,
    };

    /// <summary>Từ chối đơn bắt buộc ghi lý do.</summary>
    public static bool LyDoTuChoiHopLe(string? lyDo) => !string.IsNullOrWhiteSpace(lyDo);

    /// <summary>
    /// Bước kế tiếp trong luồng N bước (P2.1b): bước sau bước hiện tại, hoặc null khi đã là bước cuối (đơn được duyệt xong).
    /// </summary>
    public static int? BuocKeTiep(int buocHienTai, int tongSoBuoc)
    {
        if (buocHienTai < 1 || tongSoBuoc < 1 || buocHienTai > tongSoBuoc)
            throw new ArgumentOutOfRangeException(nameof(buocHienTai), "Bước hiện tại nằm ngoài luồng duyệt.");
        return buocHienTai < tongSoBuoc ? buocHienTai + 1 : null;
    }
}
