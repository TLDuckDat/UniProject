using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Upm.Application.Files;
using Upm.Application.TienDo;
using Upm.Domain.Common;

namespace Upm.Infrastructure.TienDo;

/// <summary>
/// Cấu hình lưu file: <c>Files:Root</c> (mặc định App_Data/tep cạnh assembly) và giới hạn tải tệp (Phần 15.4).
/// <c>GioiHanToiDaMB</c> là THAM SỐ DUY NHẤT của giới hạn truyền tải: nginx, IIS, Kestrel và FormOptions đều dẫn xuất từ đó.
/// </summary>
public sealed class TepOptions
{
    public const string Section = "Files";
    public string? Root { get; set; }

    /// <summary>Trần dung lượng mọi tệp tải lên (MB). Dẫn xuất ra nginx/IIS/Kestrel/FormOptions (+10%).</summary>
    public int GioiHanToiDaMB { get; set; } = 100;

    /// <summary>Quyết định tạm – cần Khoa xác nhận: quyển ĐATN (NopQuyen, BanSuaGap, BanSuaSauBV, BanCuoi).</summary>
    public int GioiHanQuyenMB { get; set; } = 100;

    /// <summary>Quyết định tạm – cần Khoa xác nhận: scan QĐ, minh chứng, báo cáo tiến độ, đính kèm, file import.</summary>
    public int GioiHanTaiLieuKhacMB { get; set; } = 20;

    public GioiHanTepTaiLen GioiHan(LoaiTepTaiLen loai) => loai switch
    {
        LoaiTepTaiLen.QuyenDATN => new GioiHanTepTaiLen(loai, GioiHanQuyenMB, GioiHanTaiLen.MaQuyenQuaGioiHan),
        _ => new GioiHanTepTaiLen(loai, GioiHanTaiLieuKhacMB, GioiHanTaiLen.MaTepQuaGioiHan),
    };

    /// <summary>Danh sách lỗi cấu hình giới hạn (rỗng = hợp lệ).</summary>
    public IReadOnlyList<string> LoiCauHinhGioiHan()
    {
        var loi = new List<string>();
        if (GioiHanToiDaMB is < 1 or > 1024)
            loi.Add($"Files:GioiHanToiDaMB phải trong khoảng 1–1024 MB (hiện {GioiHanToiDaMB}).");
        if (GioiHanQuyenMB is < 1 || GioiHanQuyenMB > GioiHanToiDaMB)
            loi.Add($"Files:GioiHanQuyenMB phải trong khoảng 1 – GioiHanToiDaMB ({GioiHanToiDaMB}) (hiện {GioiHanQuyenMB}).");
        if (GioiHanTaiLieuKhacMB is < 1 || GioiHanTaiLieuKhacMB > GioiHanToiDaMB)
            loi.Add($"Files:GioiHanTaiLieuKhacMB phải trong khoảng 1 – GioiHanToiDaMB ({GioiHanToiDaMB}) (hiện {GioiHanTaiLieuKhacMB}).");
        return loi;
    }
}

/// <summary>Kiểm cấu hình giới hạn tải tệp khi khởi động: sai thì không chạy (tránh giới hạn lệch giữa các lớp).</summary>
public sealed class TepOptionsValidator : Microsoft.Extensions.Options.IValidateOptions<TepOptions>
{
    public Microsoft.Extensions.Options.ValidateOptionsResult Validate(string? name, TepOptions options)
    {
        var loi = options.LoiCauHinhGioiHan();
        return loi.Count == 0
            ? Microsoft.Extensions.Options.ValidateOptionsResult.Success
            : Microsoft.Extensions.Options.ValidateOptionsResult.Fail(loi);
    }
}

/// <summary>
/// Cài đặt <see cref="IFileStorage"/> trên ổ đĩa. Khóa lưu trữ = năm/tháng/GUID.ext; không dùng tên gốc từ client
/// (chống path traversal). Hash SHA-256 tính khi ghi.
/// </summary>
public sealed class LocalFileStorage(IConfiguration configuration) : IFileStorage
{
    private static readonly char[] KyTuLaCam = Path.GetInvalidFileNameChars();
    private readonly string _root = configuration["Files:Root"] is { Length: > 0 } r
        ? r
        : Path.Combine(AppContext.BaseDirectory, "App_Data", "tep");

    public async Task<TepLuuKetQua> LuuAsync(Stream noiDung, string tenGoc, string contentType, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(noiDung);
        var ext = Path.GetExtension(tenGoc).ToLowerInvariant();
        if (ext.Length is 0 or > 10 || ext.AsSpan(1).ContainsAny(KyTuLaCam)) ext = string.Empty;
        var khoa = Path.Combine(DateTime.UtcNow.ToString("yyyy", System.Globalization.CultureInfo.InvariantCulture),
            DateTime.UtcNow.ToString("MM", System.Globalization.CultureInfo.InvariantCulture),
            Guid.NewGuid().ToString("N") + ext);
        var duongDan = Path.Combine(_root, khoa);
        Directory.CreateDirectory(Path.GetDirectoryName(duongDan)!);

        using var sha = SHA256.Create();
        long tong = 0;
        await using (var ghi = new FileStream(duongDan, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
        {
            var buffer = new byte[81920];
            int doc;
            while ((doc = await noiDung.ReadAsync(buffer.AsMemory(0, buffer.Length), ct)) > 0)
            {
                sha.TransformBlock(buffer, 0, doc, null, 0);
                await ghi.WriteAsync(buffer.AsMemory(0, doc), ct);
                tong += doc;
            }
        }
        sha.TransformFinalBlock([], 0, 0);
        var hash = Convert.ToHexString(sha.Hash!).ToLowerInvariant();
        return new TepLuuKetQua(khoa.Replace(Path.DirectorySeparatorChar, '/'), tong, hash);
    }

    public Task<Stream> DocAsync(string duongDan, CancellationToken ct = default)
    {
        var full = Path.GetFullPath(Path.Combine(_root, duongDan));
        if (!full.StartsWith(Path.GetFullPath(_root), StringComparison.OrdinalIgnoreCase))
            throw new DomainException("UPM_FILE_DUONG_DAN_KHONG_HOP_LE", "Đường dẫn file không hợp lệ.");
        Stream s = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        return Task.FromResult(s);
    }
}
