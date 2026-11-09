using PdfSharp.Fonts;

namespace Upm.Infrastructure.Pdf;

/// <summary>
/// Cung cấp font <b>nhúng trong assembly</b> (Noto Sans, SIL OFL 1.1, có đủ tiếng Việt) cho PDFsharp.
/// Không dùng font cài sẵn trên máy: PDF in ra giống nhau trên mọi môi trường.
/// </summary>
internal sealed class NotoFontResolver : IFontResolver
{
    private const string Regular = "NotoSans-Regular";
    private const string Bold = "NotoSans-Bold";

    private static readonly Dictionary<string, Lazy<byte[]>> Fonts = new()
    {
        [Regular] = new Lazy<byte[]>(() => DocTaiNguyen("NotoSans-Regular.ttf")),
        [Bold] = new Lazy<byte[]>(() => DocTaiNguyen("NotoSans-Bold.ttf")),
    };

    /// <summary>Mọi họ chữ đều ánh xạ sang Noto Sans; chỉ đổi Regular/Bold theo độ đậm.</summary>
    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) =>
        new(isBold ? Bold : Regular);

    public byte[]? GetFont(string faceName) =>
        Fonts.TryGetValue(faceName, out var font) ? font.Value : null;

    private static byte[] DocTaiNguyen(string tenFile)
    {
        using var stream = typeof(NotoFontResolver).Assembly.GetManifestResourceStream($"Upm.Fonts.{tenFile}")
            ?? throw new InvalidOperationException($"Thiếu font nhúng {tenFile}.");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
}
