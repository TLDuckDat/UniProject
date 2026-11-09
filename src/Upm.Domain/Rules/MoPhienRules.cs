namespace Upm.Domain.Rules;

/// <summary>Kiểm tra tại buổi mở phiên (Phần 11.5): K1 được tính lại tại NGÀY BẢO VỆ (E12).</summary>
public static class MoPhienRules
{
    /// <summary>E12: kỷ luật phát sinh trước/tại ngày bảo vệ → K1 không đạt → T15 (rút khỏi lịch).</summary>
    public static KetQuaLuat KiemTraK1TaiNgayBaoVe(IReadOnlyList<KyLuat> kyLuat, DateOnly ngayBaoVe) =>
        XetGiao.XetKyLuat(MaLuat.K1, kyLuat, ngayBaoVe, "E12");

    /// <summary>E06: minh chứng vắng có lý do nộp trong 5 ngày làm việc kể từ ngày bảo vệ (thứ Bảy, Chủ nhật không tính).</summary>
    public static DateOnly HanNopMinhChung(DateOnly ngayBaoVe, int soNgayLamViec = 5)
    {
        var ngay = ngayBaoVe;
        var dem = 0;
        while (dem < soNgayLamViec)
        {
            ngay = ngay.AddDays(1);
            if (ngay.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) dem++;
        }
        return ngay;
    }
}
