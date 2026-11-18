using Upm.Application.Files;
using Upm.Application.TienDo;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.TienDo;
using Microsoft.Extensions.Options;

namespace Upm.Infrastructure.Files;

internal sealed class TepTaiLenService(UpmDbContext db, IFileStorage files, IOptions<TepOptions> tepOptions) : ITepTaiLenService
{
    public async Task<TepTaiLenKetQua> TaiLenAsync(Stream noiDung, string tenFile, string contentType, CancellationToken ct = default)
    {
        // Tệp đính kèm dùng chung (scan QĐ, minh chứng đơn, báo cáo…) thuộc nhóm tệp khác.
        var gioiHan = tepOptions.Value.GioiHan(LoaiTepTaiLen.TaiLieuKhac);
        var id = await TepUploadHelper.LuuAsync(db, files, gioiHan, noiDung, tenFile, contentType, ct);
        return new TepTaiLenKetQua(id, Path.GetFileName(tenFile));
    }
}
