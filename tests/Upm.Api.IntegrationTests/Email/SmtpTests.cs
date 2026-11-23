using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Containers;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Upm.Infrastructure.TienDo;

namespace Upm.Api.IntegrationTests.Email;

/// <summary>v1.0.1 · Chọn chế độ bảo mật SMTP và kiểm cấu hình khi khởi động (unit test, không cần API).</summary>
public sealed class SmtpCauHinhTests
{
    [Theory]
    [InlineData(SmtpBaoMat.None, SecureSocketOptions.None)]
    [InlineData(SmtpBaoMat.StartTls, SecureSocketOptions.StartTls)]
    [InlineData(SmtpBaoMat.SslOnConnect, SecureSocketOptions.SslOnConnect)]
    public void Chon_che_do_MailKit_tuong_minh(SmtpBaoMat baoMat, SecureSocketOptions mong) =>
        Assert.Equal(mong, SmtpOptions.CheDoMailKit(baoMat));

    [Fact]
    public void Mac_dinh_production_la_StartTls_cong_587()
    {
        var o = new SmtpOptions();
        Assert.Equal((587, SmtpBaoMat.StartTls), (o.Port, o.BaoMat));
    }

    [Fact]
    public void Production_thieu_Host_bao_loi_ro()
    {
        var kq = Kiem("Production", new SmtpOptions());
        Assert.True(kq.Failed);
        Assert.Contains("Smtp:Host", kq.FailureMessage);
    }

    [Fact]
    public void Production_mat_khau_qua_ket_noi_khong_ma_hoa_bi_chan()
    {
        var kq = Kiem("Production", new SmtpOptions { Host = "smtp.utc.edu.vn", BaoMat = SmtpBaoMat.None, User = "upm", Password = "x" });
        Assert.True(kq.Failed);
        Assert.Contains("không mã hóa", kq.FailureMessage);
    }

    [Fact]
    public void Production_User_va_Password_phai_di_cung_nhau()
    {
        var kq = Kiem("Production", new SmtpOptions { Host = "smtp.utc.edu.vn", User = "upm" });
        Assert.True(kq.Failed);
        Assert.Contains("Smtp__User và Smtp__Password", kq.FailureMessage);
    }

    [Fact]
    public void Production_day_du_StartTls_co_dang_nhap_hop_le()
    {
        var kq = Kiem("Production", new SmtpOptions { Host = "smtp.utc.edu.vn", User = "upm", Password = "bi-mat" });
        Assert.True(kq.Succeeded, kq.FailureMessage);
    }

    [Fact]
    public void Development_khong_bat_buoc_Host()
    {
        Assert.True(Kiem("Development", new SmtpOptions()).Succeeded);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public void Mat_khau_trong_tep_appsettings_bi_chan_o_moi_moi_truong(string moiTruong)
    {
        var json = new MemoryStream(Encoding.UTF8.GetBytes("""{ "Smtp": { "Password": "lo-trong-tep" } }"""));
        var cfg = new ConfigurationBuilder().AddJsonStream(json).Build();
        var kq = Kiem(moiTruong, new SmtpOptions { Host = "smtp.utc.edu.vn", User = "upm", Password = "lo-trong-tep" }, cfg);
        Assert.True(kq.Failed);
        Assert.Contains("Smtp:Password chỉ được đặt bằng biến môi trường", kq.FailureMessage);
    }

    [Fact]
    public void Mat_khau_tu_bien_moi_truong_hop_le()
    {
        // Biến môi trường (và mọi nguồn không phải tệp JSON) được phép.
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:User"] = "upm",
            ["Smtp:Password"] = "tu-bien-moi-truong",
        }).Build();
        var kq = Kiem("Production", new SmtpOptions { Host = "smtp.utc.edu.vn", User = "upm", Password = "tu-bien-moi-truong" }, cfg);
        Assert.True(kq.Succeeded, kq.FailureMessage);
    }

    private static ValidateOptionsResult Kiem(string moiTruong, SmtpOptions o, IConfiguration? cfg = null) =>
        new SmtpOptionsValidator(new MoiTruong(moiTruong), cfg ?? new ConfigurationBuilder().Build()).Validate(null, o);

    private sealed class MoiTruong(string ten) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = ten;
        public string ApplicationName { get; set; } = "Upm.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}

/// <summary>
/// v1.0.1 · Gửi thật qua SMTP tới Mailpit (container Testcontainers, không TLS): không đăng nhập và có đăng nhập
/// (Mailpit chấp nhận mọi tài khoản qua kênh thường). Kiểm thư đến qua API của Mailpit.
/// </summary>
public sealed class SmtpMailpitTests : IAsyncLifetime
{
    private readonly IContainer _mailpit = new ContainerBuilder()
        .WithImage("axllent/mailpit:latest")
        .WithEnvironment("MP_SMTP_AUTH_ACCEPT_ANY", "1")
        .WithEnvironment("MP_SMTP_AUTH_ALLOW_INSECURE", "1")
        .WithPortBinding(1025, true)
        .WithPortBinding(8025, true)
        .WithWaitStrategy(Wait.ForUnixContainer().UntilHttpRequestIsSucceeded(r => r.ForPort(8025).ForPath("/api/v1/info")))
        .Build();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await _mailpit.StartAsync();

    public async ValueTask DisposeAsync() => await _mailpit.DisposeAsync();

    [Fact]
    public async Task Gui_qua_Mailpit_khong_TLS_co_va_khong_dang_nhap()
    {
        var host = _mailpit.Hostname;
        var smtpPort = _mailpit.GetMappedPublicPort(1025);
        var khongDangNhap = new SmtpEmailSender(Options.Create(new SmtpOptions
        {
            Host = host, Port = smtpPort, BaoMat = SmtpBaoMat.None, From = "upm@utc.edu.vn",
        }));
        var coDangNhap = new SmtpEmailSender(Options.Create(new SmtpOptions
        {
            Host = host, Port = smtpPort, BaoMat = SmtpBaoMat.None, From = "upm@utc.edu.vn", User = "upm", Password = "mat-khau-thu",
        }));

        await khongDangNhap.GuiAsync("sv@utc.edu.vn", "Nhắc việc không đăng nhập", "Nội dung 1", Ct);
        await coDangNhap.GuiAsync("gv@utc.edu.vn", "Nhắc việc có đăng nhập", "Nội dung 2", Ct);

        using var http = new HttpClient { BaseAddress = new Uri($"http://{host}:{_mailpit.GetMappedPublicPort(8025)}") };
        var ds = await http.GetFromJsonAsync<JsonElement>("/api/v1/messages", Ct);
        var tieuDe = ds.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("Subject").GetString()).ToList();
        Assert.Contains("Nhắc việc không đăng nhập", tieuDe);
        Assert.Contains("Nhắc việc có đăng nhập", tieuDe);
    }

    [Fact]
    public async Task Thieu_Host_khi_gui_bao_loi_ro_de_hang_doi_ghi_lai()
    {
        var sender = new SmtpEmailSender(Options.Create(new SmtpOptions()));
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => sender.GuiAsync("a@utc.edu.vn", "t", "n", Ct));
        Assert.Contains("Smtp:Host", ex.Message);
    }
}
