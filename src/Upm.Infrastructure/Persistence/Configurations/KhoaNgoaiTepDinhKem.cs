using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Upm.Domain.Entities;

namespace Upm.Infrastructure.Persistence.Configurations;

/// <summary>
/// Khóa ngoại mọi cột tệp đính kèm → <see cref="TepDinhKem"/>. Không cho xóa tệp đang được tham chiếu (Restrict).
/// Áp dụng ở một chỗ để không rải FK vào từng cấu hình bảng.
/// </summary>
internal static class KhoaNgoaiTepDinhKem
{
    public static void Ap(ModelBuilder modelBuilder)
    {
        Fk<BaoCaoTienDo>(modelBuilder, x => x.FileId);
        Fk<PhieuGiaoNhiemVu>(modelBuilder, x => x.FileId);
        Fk<PhienBanQuyen>(modelBuilder, x => x.FileId);
        Fk<PhienBanQuyen>(modelBuilder, x => x.FileDinhKemId);
        Fk<KetQuaKiemTraDaoVan>(modelBuilder, x => x.FileBaoCaoId);
        Fk<DonTu>(modelBuilder, x => x.FileMinhChungId);
        Fk<BienBan>(modelBuilder, x => x.FileId);
        Fk<QuyetDinh>(modelBuilder, x => x.FileScanId);
        Fk<LichBaoVe>(modelBuilder, x => x.MinhChungVangFileId);
    }

    private static void Fk<T>(ModelBuilder modelBuilder, Expression<Func<T, object?>> cot) where T : class =>
        modelBuilder.Entity<T>().HasOne<TepDinhKem>().WithMany().HasForeignKey(cot).OnDelete(DeleteBehavior.Restrict);
}
