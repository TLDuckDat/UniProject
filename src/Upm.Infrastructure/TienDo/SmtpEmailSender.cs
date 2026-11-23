using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;
using Upm.Application.TienDo;

namespace Upm.Infrastructure.TienDo;

/// <summary>
/// Gửi email qua SMTP theo <see cref="SmtpOptions"/>: chế độ bảo mật tường minh (None/StartTls/SslOnConnect) và đăng nhập khi có
/// <c>Smtp__User</c>. Cấu hình production được kiểm khi khởi động (<see cref="SmtpOptionsValidator"/>). Lỗi gửi được NÉM RA để
/// hàng đợi <see cref="EmailChoService"/> ghi số lần thử/lỗi cuối và gửi lại (không nuốt lỗi).
/// </summary>
public sealed class SmtpEmailSender(IOptions<SmtpOptions> options) : IEmailSender
{
    public async Task GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken ct = default)
    {
        var o = options.Value;
        if (string.IsNullOrWhiteSpace(o.Host))
            throw new InvalidOperationException("Chưa cấu hình Smtp:Host (biến môi trường Smtp__Host): không gửi được email.");
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(o.From));
        message.To.Add(MailboxAddress.Parse(denEmail));
        message.Subject = tieuDe;
        message.Body = new TextPart("plain") { Text = noiDung };
        using var client = new SmtpClient();
        await client.ConnectAsync(o.Host, o.Port, SmtpOptions.CheDoMailKit(o.BaoMat), ct);
        if (o.CoDangNhap)
            await client.AuthenticateAsync(o.User, o.Password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
