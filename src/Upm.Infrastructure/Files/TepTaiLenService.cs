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
        var gioiHan = (long)tepOptions.Value.KichThuocToiDaMB * 1024 * 1024;
        var id = await TepUploadHelper.LuuAsync(db, files, gioiHan, noiDung, tenFile, contentType, ct);
        return new TepTaiLenKetQua(id, Path.GetFileName(tenFile));
    }
}
