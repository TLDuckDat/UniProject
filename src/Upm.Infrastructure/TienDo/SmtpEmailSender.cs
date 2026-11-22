using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using Upm.Application.TienDo;

namespace Upm.Infrastructure.TienDo;

/// <summary>
/// Gửi email qua SMTP: <c>Smtp:Host</c>, <c>Smtp:Port</c>, <c>Smtp:From</c> (appsettings.json; production đặt biến môi trường
/// Smtp__Host…; dev: Mailpit <c>localhost:1025</c> trong appsettings.Development.json). Không còn mặc định ngầm localhost:1025:
/// thiếu Smtp:Host thì lỗi rõ ràng. Lỗi gửi được NÉM RA để hàng đợi <see cref="EmailChoService"/>
/// ghi số lần thử/lỗi cuối và gửi lại (không nuốt lỗi).
/// </summary>
public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task GuiAsync(string denEmail, string tieuDe, string noiDung, CancellationToken ct = default)
    {
        var host = configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
            throw new InvalidOperationException("Chưa cấu hình Smtp:Host (biến môi trường Smtp__Host): không gửi được email.");
        var port = configuration.GetValue("Smtp:Port", 25);
        var from = configuration["Smtp:From"] ?? "upm@utc.edu.vn";
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(from));
        message.To.Add(MailboxAddress.Parse(denEmail));
        message.Subject = tieuDe;
        message.Body = new TextPart("plain") { Text = noiDung };
        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.None, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
