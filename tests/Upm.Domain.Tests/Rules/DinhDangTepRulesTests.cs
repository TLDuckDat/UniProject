using System.IO.Compression;
using System.Text;
using Upm.Domain.Rules;

namespace Upm.Domain.Tests.Rules;

/// <summary>Kiểm định dạng tệp theo nội dung (magic bytes), không theo đuôi file.</summary>
public sealed class DinhDangTepRulesTests
{
    [Fact]
    public void Tep_PDF_phai_bat_dau_bang_magic_bytes_PDF_dash()
    {
        Assert.True(DinhDangTepRules.LaPdf("%PDF-1.7 noi dung"u8));
        Assert.False(DinhDangTepRules.LaPdf("%PDF quyen"u8), "Thiếu dấu '-' sau %PDF không phải PDF hợp lệ.");
        Assert.False(DinhDangTepRules.LaPdf("MZ\x90\x00"u8), "File EXE đổi đuôi thành .pdf phải bị loại.");
        Assert.False(DinhDangTepRules.LaPdf(ReadOnlySpan<byte>.Empty));
    }

    [Fact]
    public void Tep_DOCX_la_zip_co_word_document_xml()
    {
        using var docx = TaoZip("word/document.xml");
        using var zipKhac = TaoZip("xl/workbook.xml");
        using var khongPhaiZip = new MemoryStream(Encoding.UTF8.GetBytes("khong phai zip"));

        Assert.True(DinhDangTepRules.LaDocx(docx));
        Assert.Equal(0, docx.Position); // vị trí đọc được khôi phục
        Assert.False(DinhDangTepRules.LaDocx(zipKhac));
        Assert.False(DinhDangTepRules.LaDocx(khongPhaiZip));
    }

    private static MemoryStream TaoZip(string tenEntry)
    {
        var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntry(tenEntry);
        }
        ms.Position = 0;
        return ms;
    }
}
