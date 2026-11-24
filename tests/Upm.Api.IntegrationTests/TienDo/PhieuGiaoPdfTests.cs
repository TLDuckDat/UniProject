using System.Text;
using Upm.Application.TienDo;
using Upm.Infrastructure.Pdf;

namespace Upm.Api.IntegrationTests.TienDo;

/// <summary>
/// Phiếu giao nhiệm vụ xuất PDF bằng PDFsharp-MigraDoc với font Noto nhúng: phải là PDF thật và trích xuất được
/// đúng chữ tiếng Việt có dấu (font nhúng đủ glyph, có ToUnicode).
/// </summary>
public sealed class PhieuGiaoPdfTests
{
    [Fact]
    public void Phieu_giao_nhiem_vu_la_PDF_that_va_trich_xuat_duoc_tieng_Viet_co_dau()
    {
        var pdf = new MigraDocPdfRenderer().DungPhieuGiaoNhiemVu(new PhieuGiaoPdfDuLieu(
            MaSV: "6551019001",
            HoTen: "Nguyễn Văn An",
            TenCTDT: "Kỹ thuật xây dựng cầu hầm",
            TenDot: "Đợt ĐATN 2026-1",
            NamHoc: "2026-2027",
            GVHD: "PGS.TS Trần Minh Cường",
            NoiDungNhiemVu: "Thiết kế cầu thép phần A",
            YeuCauSanPham: "Bản vẽ và thuyết minh",
            NgayGiao: new DateOnly(2026, 11, 9)));

        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(pdf, 0, 5));

        using var doc = UglyToad.PdfPig.PdfDocument.Open(pdf);
        // PdfPig không luôn chèn khoảng trắng giữa các từ: so sánh sau khi bỏ khoảng trắng; dấu tiếng Việt vẫn được kiểm.
        var text = BoKhoangTrang(string.Join("", doc.GetPages().Select(p => p.Text)));
        Assert.Contains(BoKhoangTrang("PHIẾU GIAO NHIỆM VỤ ĐỒ ÁN TỐT NGHIỆP"), text);
        Assert.Contains(BoKhoangTrang("Nguyễn Văn An"), text);
        Assert.Contains(BoKhoangTrang("Thiết kế cầu thép phần A"), text);
        Assert.Contains(BoKhoangTrang("Giảng viên hướng dẫn"), text);
        Assert.Contains(BoKhoangTrang("Trang"), text);
    }

    private static string BoKhoangTrang(string s) => new(s.Where(c => !char.IsWhiteSpace(c)).ToArray());
}
