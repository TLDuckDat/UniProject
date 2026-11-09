namespace Upm.Infrastructure.TienDo;

/// <summary>Vỏ Hangfire cho <see cref="EmailChoService.GuiLaiAsync"/>: gửi lại thư lỗi, mỗi bản nhắc tối đa 5 lần.</summary>
public sealed class GuiLaiEmailHangfireJob(EmailChoService service)
{
    public const string IdLich = "upm-gui-lai-email-15-phut";

    public async Task ChayAsync(CancellationToken ct)
    {
        await service.GuiLaiAsync(ct);
    }
}
