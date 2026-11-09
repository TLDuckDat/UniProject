using System.Globalization;
using System.Text.Json;
using Hangfire;
using Hangfire.Server;
using Hangfire.States;
using Hangfire.Storage;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Abstractions;
using Upm.Application.Workflow;
using Upm.Domain.Common;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Workflow;

/// <summary>
/// Job Hangfire "Xét điều kiện bảo vệ" của một đợt (chạy theo lệnh của Phòng ĐT). Tiến độ ghi vào job parameter
/// <c>Progress</c> ("đã xử lý/tổng/lỗi"), <c>Errors</c> (JSON), <c>Result</c> (JSON kết quả khi xong).
/// Không tự retry: lỗi thì chạy lại (runner idempotent).
/// </summary>
public sealed class XetBaoVeDotHangfireJob(IXetBaoVeBatchRunner runner)
{
    internal const string ThamSoDot = "DotId";
    internal const string ThamSoTienDo = "Progress";
    internal const string ThamSoLoi = "Errors";
    internal const string ThamSoKetQua = "Result";

    [Queue("default")]
    [AutomaticRetry(Attempts = 0)]
    [JobDisplayName("Xét điều kiện bảo vệ ĐATN – đợt {0}")]
    public async Task ChayAsync(long dotId, long? nguoiChayId, PerformContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.SetJobParameter(ThamSoDot, dotId.ToString(CultureInfo.InvariantCulture));
        var soLoiDaGhi = -1;
        var progress = new DongBoProgress<XetBaoVeTienDo>(item =>
        {
            context.SetJobParameter(ThamSoTienDo, $"{item.DaXuLy}/{item.TongSo}/{item.Loi.Count}");
            if (item.Loi.Count != soLoiDaGhi)
            {
                soLoiDaGhi = item.Loi.Count;
                context.SetJobParameter(ThamSoLoi, JsonSerializer.Serialize(item.Loi));
            }
        });
        var ketQua = await runner.ChayAsync(dotId, nguoiChayId, progress, ct);
        context.SetJobParameter(ThamSoKetQua, JsonSerializer.Serialize(ketQua));
    }

    /// <summary>IProgress gọi đồng bộ (Progress&lt;T&gt; mặc định đẩy qua SynchronizationContext – sai thứ tự).</summary>
    private sealed class DongBoProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}

/// <summary>Job hằng ngày: xét lại hồ sơ đang HOAN_BAO_VE (T13) và chuyển quá hạn hoãn (T14) cho mọi đợt đang mở.</summary>
public sealed class XetBaoVeHangNgayHangfireJob(IXetBaoVeBatchRunner runner, UpmDbContext db, IClock clock)
{
    public const string IdLich = "upm-xet-bao-ve-hang-ngay";

    [Queue("default")]
    [AutomaticRetry(Attempts = 0)]
    [JobDisplayName("Xét lại bảo vệ và hết hạn hoãn hằng ngày")]
    public async Task ChayAsync(CancellationToken ct)
    {
        var dotIds = await db.DotDATN.AsNoTracking().Where(x => x.TrangThai != TrangThaiDot.Dong)
            .OrderBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);
        foreach (var dotId in dotIds)
        {
            await runner.ChayAsync(dotId, null, null, ct, boQuaNeuDauVaoKhongDoi: true);
        }
        await runner.ChuyenQuaHanHoanAsync(clock.Today, ct);
    }
}

/// <summary>Đưa job xét bảo vệ vào hàng đợi, nhớ job gần nhất của từng đợt và đọc tiến độ/kết quả.</summary>
public sealed class XetBaoVeJobScheduler(IBackgroundJobClient jobs, JobStorage storage) : IXetBaoVeJobScheduler
{
    private static readonly HashSet<string> TrangThaiDangChay =
        new([EnqueuedState.StateName, ProcessingState.StateName, ScheduledState.StateName, AwaitingState.StateName],
            StringComparer.OrdinalIgnoreCase);

    public XetBaoVeJobItem DuaVaoHangDoi(long dotId, long? nguoiChayId)
    {
        if (LayGanNhat(dotId) is { } dangCo && TrangThaiDangChay.Contains(dangCo.TrangThai))
            throw new DomainException("UPM_XET_BAO_VE_DANG_CHAY", "Đợt đang có lượt xét bảo vệ chưa chạy xong. Hãy chờ lượt đó kết thúc.");

        var jobId = jobs.Create<XetBaoVeDotHangfireJob>(
            job => job.ChayAsync(dotId, nguoiChayId, null!, CancellationToken.None), new EnqueuedState());
        using (var connection = storage.GetConnection())
        using (var tx = connection.CreateWriteTransaction())
        {
            tx.SetRangeInHash(KhoaHash(dotId), [new KeyValuePair<string, string>("JobId", jobId)]);
            tx.Commit();
        }
        return Lay(dotId, jobId) ?? new XetBaoVeJobItem(jobId, dotId, EnqueuedState.StateName, 0, 0, [], null);
    }

    public XetBaoVeJobItem? LayGanNhat(long dotId)
    {
        using var connection = storage.GetConnection();
        var hash = connection.GetAllEntriesFromHash(KhoaHash(dotId));
        return hash is not null && hash.TryGetValue("JobId", out var jobId) ? Lay(dotId, jobId) : null;
    }

    public XetBaoVeJobItem? Lay(long dotId, string jobId)
    {
        using var connection = storage.GetConnection();
        // Job của đợt khác (hoặc không phải job xét bảo vệ) → coi như không tồn tại.
        var dotCuaJob = DocThamSo(connection, jobId, XetBaoVeDotHangfireJob.ThamSoDot);
        if (!string.Equals(dotCuaJob, dotId.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)) return null;

        var trangThai = connection.GetStateData(jobId)?.Name ?? EnqueuedState.StateName;
        var tienDo = (DocThamSo(connection, jobId, XetBaoVeDotHangfireJob.ThamSoTienDo) ?? "0/0/0").Split('/');
        var loiJson = DocThamSo(connection, jobId, XetBaoVeDotHangfireJob.ThamSoLoi);
        var loi = string.IsNullOrEmpty(loiJson)
            ? []
            : JsonSerializer.Deserialize<List<XetBaoVeLoiItem>>(loiJson) ?? [];
        var ketQuaJson = DocThamSo(connection, jobId, XetBaoVeDotHangfireJob.ThamSoKetQua);
        var ketQua = string.IsNullOrEmpty(ketQuaJson) ? null : JsonSerializer.Deserialize<XetBaoVeTongKet>(ketQuaJson);
        return new XetBaoVeJobItem(jobId, dotId, trangThai, So(tienDo, 0), So(tienDo, 1), loi, ketQua);
    }

    /// <summary>SetJobParameter lưu giá trị dạng JSON (chuỗi có dấu nháy) – connection trả chuỗi thô nên phải giải mã.</summary>
    private static string? DocThamSo(IStorageConnection connection, string jobId, string name)
    {
        var raw = connection.GetJobParameter(jobId, name);
        return raw is not null && raw.StartsWith('"') ? JsonSerializer.Deserialize<string>(raw) : raw;
    }

    private static int So(string[] parts, int index) =>
        parts.Length > index && int.TryParse(parts[index], CultureInfo.InvariantCulture, out var value) ? value : 0;

    private static string KhoaHash(long dotId) => $"upm:xet-bao-ve:dot:{dotId.ToString(CultureInfo.InvariantCulture)}";
}

/// <summary>Gắn DotId ngay khi tạo job để kiểm tra phạm vi cả khi job còn Enqueued.</summary>
public sealed class XetBaoVeJobMetadataFilter : Hangfire.Client.IClientFilter
{
    public void OnCreating(Hangfire.Client.CreatingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (context.Job.Type != typeof(XetBaoVeDotHangfireJob) || context.Job.Args.Count == 0) return;
        if (context.Job.Args[0] is long dotId)
        {
            context.SetJobParameter(XetBaoVeDotHangfireJob.ThamSoDot, dotId.ToString(CultureInfo.InvariantCulture));
            context.SetJobParameter(XetBaoVeDotHangfireJob.ThamSoTienDo, "0/0/0");
        }
    }

    public void OnCreated(Hangfire.Client.CreatedContext context) { }
}
