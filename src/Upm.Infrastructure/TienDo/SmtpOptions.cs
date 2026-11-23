using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Upm.Infrastructure.TienDo;

/// <summary>Chế độ bảo mật kết nối SMTP (v1.0.1).</summary>
public enum SmtpBaoMat
{
    /// <summary>Không mã hóa (chỉ dev: Mailpit).</summary>
    None,

    /// <summary>Kết nối thường rồi nâng cấp TLS (STARTTLS) – mặc định production, cổng 587.</summary>
    StartTls,

    /// <summary>TLS ngay khi kết nối (SMTPS) – thường cổng 465.</summary>
    SslOnConnect,
}

/// <summary>
/// Cấu hình SMTP (section <c>Smtp</c>). Giá trị không bí mật trong appsettings.json (production: StartTls, 587); máy chủ của
/// trường đặt bằng biến môi trường <c>Smtp__Host</c>; tài khoản <c>Smtp__User</c>/<c>Smtp__Password</c> CHỈ từ biến môi trường.
/// Dev: Mailpit <c>localhost:1025</c>, None (appsettings.Development.json). Xem docs/TRIEN-KHAI.md mục 2.
/// </summary>
public sealed class SmtpOptions
{
    public const string Section = "Smtp";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public SmtpBaoMat BaoMat { get; set; } = SmtpBaoMat.StartTls;
    public string From { get; set; } = "upm@utc.edu.vn";
    public string? User { get; set; }
    public string? Password { get; set; }

    public bool CoDangNhap => !string.IsNullOrEmpty(User);

    /// <summary>Ánh xạ chế độ bảo mật sang MailKit (không dùng Auto: chế độ phải tường minh).</summary>
    public static SecureSocketOptions CheDoMailKit(SmtpBaoMat baoMat) => baoMat switch
    {
        SmtpBaoMat.None => SecureSocketOptions.None,
        SmtpBaoMat.StartTls => SecureSocketOptions.StartTls,
        SmtpBaoMat.SslOnConnect => SecureSocketOptions.SslOnConnect,
        _ => throw new ArgumentOutOfRangeException(nameof(baoMat), baoMat, "Chế độ bảo mật SMTP không hợp lệ."),
    };
}

/// <summary>
/// Kiểm cấu hình SMTP khi khởi động (ValidateOnStart). Production: thiếu/sai cấu hình bắt buộc → API dừng với thông báo nêu
/// đúng khóa. Mọi môi trường: tài khoản SMTP đặt trong tệp appsettings*.json → dừng (chỉ được đặt bằng biến môi trường).
/// </summary>
public sealed class SmtpOptionsValidator(IHostEnvironment env, IConfiguration configuration) : IValidateOptions<SmtpOptions>
{
    public ValidateOptionsResult Validate(string? name, SmtpOptions o)
    {
        ArgumentNullException.ThrowIfNull(o);
        var loi = new List<string>();

        foreach (var khoa in new[] { "User", "Password" })
        {
            if (DatTrongTepCauHinh($"{SmtpOptions.Section}:{khoa}"))
                loi.Add($"Smtp:{khoa} chỉ được đặt bằng biến môi trường Smtp__{khoa}, không đặt trong appsettings*.json.");
        }

        if (env.IsProduction())
        {
            if (string.IsNullOrWhiteSpace(o.Host))
                loi.Add("Chưa cấu hình Smtp:Host (biến môi trường Smtp__Host): production cần máy chủ SMTP của trường.");
            if (o.Port is < 1 or > 65535)
                loi.Add($"Smtp:Port phải trong khoảng 1–65535 (hiện {o.Port}).");
            if (!Enum.IsDefined(o.BaoMat))
                loi.Add("Smtp:BaoMat phải là None, StartTls hoặc SslOnConnect.");
            if (!MailboxAddress.TryParse(o.From, out _))
                loi.Add($"Smtp:From không phải địa chỉ email hợp lệ (hiện \"{o.From}\").");
            if (string.IsNullOrEmpty(o.User) != string.IsNullOrEmpty(o.Password))
                loi.Add("Smtp__User và Smtp__Password phải đặt cùng nhau (hoặc cùng bỏ trống nếu máy chủ không yêu cầu đăng nhập).");
            if (o.CoDangNhap && o.BaoMat == SmtpBaoMat.None)
                loi.Add("Không gửi mật khẩu SMTP qua kết nối không mã hóa: đặt Smtp:BaoMat = StartTls hoặc SslOnConnect.");
        }

        return loi.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(loi);
    }

    /// <summary>Khóa có giá trị đến từ một tệp JSON (appsettings*.json) – không phải biến môi trường hay nguồn khác.</summary>
    private bool DatTrongTepCauHinh(string khoa) =>
        configuration is IConfigurationRoot root
        && root.Providers.Any(p => p.GetType().Name.StartsWith("Json", StringComparison.Ordinal)
            && p.TryGet(khoa, out var v) && !string.IsNullOrEmpty(v));
}
