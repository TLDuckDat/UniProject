using System.IO.Compression;

namespace Upm.Domain.Rules;

/// <summary>
/// Kiểm định dạng file theo <b>nội dung</b> (magic bytes), không tin đuôi file do client gửi.
/// PDF: bắt đầu bằng <c>%PDF-</c>. DOCX: là file zip có <c>word/document.xml</c>.
/// </summary>
public static class DinhDangTepRules
{
    private static ReadOnlySpan<byte> MagicPdf => "%PDF-"u8;

    public static bool LaPdf(ReadOnlySpan<byte> dau) =>
        dau.Length >= MagicPdf.Length && dau[..MagicPdf.Length].SequenceEqual(MagicPdf);

    /// <summary>Stream phải seekable; vị trí đọc được khôi phục sau khi kiểm tra.</summary>
    public static bool LaDocx(Stream noi)
    {
        ArgumentNullException.ThrowIfNull(noi);
        if (!noi.CanSeek) throw new ArgumentException("Cần stream seekable để kiểm DOCX.", nameof(noi));

        var viTri = noi.Position;
        try
        {
            using var zip = new ZipArchive(noi, ZipArchiveMode.Read, leaveOpen: true);
            return zip.GetEntry("word/document.xml") is not null;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        finally
        {
            noi.Position = viTri;
        }
    }
}
