using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;
using PdfSharp.Fonts;
using Upm.Application.TienDo;

namespace Upm.Infrastructure.Pdf;

/// <summary>
/// Dựng PDF bằng PDFsharp-MigraDoc (MIT). Font Noto Sans nhúng qua <see cref="NotoFontResolver"/>.
/// Bố cục giữ nguyên mẫu phiếu giao nhiệm vụ trước đây (QuestPDF).
/// </summary>
public sealed class MigraDocPdfRenderer : IPdfRenderer
{
    private const string TenFont = "NotoSans";

    static MigraDocPdfRenderer()
    {
        GlobalFontSettings.FontResolver = new NotoFontResolver();
    }

    public byte[] DungPhieuGiaoNhiemVu(PhieuGiaoPdfDuLieu d)
    {
        var doc = new Document();
        var normal = doc.Styles[StyleNames.Normal]!;
        normal.Font.Name = TenFont;
        normal.Font.Size = 11;

        var section = doc.AddSection();
        section.PageSetup.PageFormat = PageFormat.A4;
        section.PageSetup.LeftMargin = "2cm";
        section.PageSetup.RightMargin = "2cm";
        section.PageSetup.TopMargin = "2cm";
        section.PageSetup.BottomMargin = "2cm";

        CanGiua(section.AddParagraph("TRƯỜNG ĐẠI HỌC GIAO THÔNG VẬN TẢI"), 10);
        CanGiua(section.AddParagraph("PHIẾU GIAO NHIỆM VỤ ĐỒ ÁN TỐT NGHIỆP"), 15, dam: true);
        CanGiua(section.AddParagraph($"{d.TenDot} – năm học {d.NamHoc}"), 10);

        section.AddParagraph().Format.SpaceAfter = 6;
        Truong(section, "Sinh viên: ", $"{d.HoTen} – MSSV {d.MaSV}");
        Truong(section, "Chương trình đào tạo: ", d.TenCTDT);
        Truong(section, "Giảng viên hướng dẫn: ", d.GVHD);
        Truong(section, "Ngày giao: ", d.NgayGiao.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));

        TieuDe(section, "1. Nội dung nhiệm vụ");
        section.AddParagraph(d.NoiDungNhiemVu);
        TieuDe(section, "2. Yêu cầu sản phẩm");
        section.AddParagraph(string.IsNullOrWhiteSpace(d.YeuCauSanPham) ? "—" : d.YeuCauSanPham);

        section.AddParagraph().Format.SpaceBefore = 24;
        var bang = section.AddTable();
        bang.Borders.Visible = false;
        bang.AddColumn("8.5cm");
        bang.AddColumn("8.5cm");
        var hang = bang.AddRow();
        KyTen(hang.Cells[0], "Giảng viên hướng dẫn");
        KyTen(hang.Cells[1], "Sinh viên");

        var chan = section.Footers.Primary.AddParagraph();
        chan.Format.Alignment = ParagraphAlignment.Right;
        chan.Format.Font.Size = 9;
        chan.AddText("Trang ");
        chan.AddPageField();

        var renderer = new PdfDocumentRenderer() { Document = doc };
        renderer.RenderDocument();
        using var ms = new MemoryStream();
        renderer.PdfDocument.Save(ms, false);
        return ms.ToArray();
    }

    private static void CanGiua(Paragraph p, int co, bool dam = false)
    {
        p.Format.Alignment = ParagraphAlignment.Center;
        p.Format.Font.Size = co;
        p.Format.Font.Bold = dam;
    }

    private static void Truong(Section section, string nhan, string giaTri)
    {
        var p = section.AddParagraph();
        p.Format.SpaceAfter = 6;
        p.AddFormattedText(nhan, TextFormat.Bold);
        p.AddText(giaTri);
    }

    private static void TieuDe(Section section, string text)
    {
        var p = section.AddParagraph(text);
        p.Format.Font.Bold = true;
        p.Format.SpaceBefore = 6;
        p.Format.SpaceAfter = 4;
    }

    private static void KyTen(Cell o, string tieu)
    {
        o.Format.Alignment = ParagraphAlignment.Center;
        var p = o.AddParagraph(tieu);
        p.Format.Font.Bold = true;
        var ghiChu = o.AddParagraph("(Ký, ghi rõ họ tên)");
        ghiChu.Format.Font.Italic = true;
        ghiChu.Format.Font.Size = 9;
    }
}
