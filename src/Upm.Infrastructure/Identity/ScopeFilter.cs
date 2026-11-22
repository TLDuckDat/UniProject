using System.Linq.Expressions;
using Upm.Application.PhanQuyen;
using Microsoft.EntityFrameworkCore;
using Upm.Domain.Entities;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Identity;

/// <summary>
/// Cài đặt <see cref="IScopeFilter"/> theo CLAUDE.md §5.8: bảng GỐC có CoSoId (DotDATN, SVTrongDot, HoiDong, QuyetDinh,
/// GiangVien, SinhVien, Khoa, PhongBaoVe) lọc trực tiếp; bảng CON đi qua navigation tới bảng gốc
/// (vd PhieuDiem → LichBaoVe → HoiDong.CoSoId). EF dịch navigation thành JOIN.
/// Entity chưa khai báo → <see cref="NotSupportedException"/> (thà lỗi còn hơn lộ dữ liệu ngoài phạm vi).
/// </summary>
public sealed class ScopeFilter(IQuyenHienTai quyen, UpmDbContext db) : IScopeFilter
{
    public async Task<IQueryable<T>> LocAsync<T>(IQueryable<T> query, IEnumerable<string>? chiVaiTro = null, CancellationToken ct = default)
        where T : class
    {
        var phamVi = (await quyen.LayAsync(ct)).PhamVi(chiVaiTro);
        if (!Bang.TryGetValue(typeof(T), out var selector))
        {
            throw new NotSupportedException($"Chưa khai báo phạm vi dữ liệu cho {typeof(T).Name} trong ScopeFilter.");
        }

        // DotDATN và PhongBaoVe chỉ có CoSoId. Người có phạm vi KHOA thấy đợt (Phần 11.5) và phòng (Giáo vụ xếp lịch,
        // quyền LichBaoVe.QuanLy) của CƠ SỞ chứa khoa đó.
        if ((typeof(T) == typeof(DotDATN) || typeof(T) == typeof(PhongBaoVe)) && !phamVi.ToanHeThong)
        {
            var khoaIds = phamVi.KhoaIds.ToArray();
            var coSoTuKhoa = khoaIds.Length == 0
                ? Array.Empty<long>()
                : await db.Khoa.AsNoTracking().Where(k => khoaIds.Contains(k.Id)).Select(k => k.CoSoId).ToArrayAsync(ct);
            var coSoIds = phamVi.CoSoIds.Concat(coSoTuKhoa).Distinct().ToArray();
            if (typeof(T) == typeof(PhongBaoVe))
            {
                var phong = (IQueryable<PhongBaoVe>)(object)query;
                return (IQueryable<T>)(object)phong.Where(x => coSoIds.Contains(x.CoSoId));
            }
            var dot = (IQueryable<DotDATN>)(object)query;
            return (IQueryable<T>)(object)dot.Where(x => coSoIds.Contains(x.CoSoId));
        }

        var s = (ScopeSelector<T>)selector;
        if (typeof(T) == typeof(SVTrongDot) && phamVi.BoMonIds.Count > 0)
        {
            // BA (15.2): Trưởng BM xử lý hồ sơ có đề tài thuộc bộ môn của mình; hồ sơ chưa có đề tài thì theo khoa của SV.
            var sv = (ScopeSelector<SVTrongDot>)(object)s;
            var coBan = phamVi.TaoBieuThuc(sv.CoSo, sv.Khoa, sv.BoMon);
            var bmIds = phamVi.BoMonIds.ToArray();
            var khoaBm = await db.BoMon.AsNoTracking().Where(b => bmIds.Contains(b.Id)).Select(b => b.KhoaId).Distinct().ToArrayAsync(ct);
            Expression<Func<SVTrongDot, bool>> theoBoMon = x => (x.DeTai != null && bmIds.Contains(x.DeTai.BoMonId))
                || (x.DeTaiId == null && khoaBm.Contains(x.CTDT.KhoaId));
            var hop = HoacBieuThuc(coBan, theoBoMon);
            return (IQueryable<T>)(object)((IQueryable<SVTrongDot>)(object)query).Where(hop);
        }

        return query.Where(phamVi.TaoBieuThuc(s.CoSo, s.Khoa, s.BoMon));
    }

    /// <summary>Ghép hai biểu thức (OR) có chung tham số.</summary>
    private static Expression<Func<T, bool>> HoacBieuThuc<T>(Expression<Func<T, bool>> a, Expression<Func<T, bool>> b)
    {
        var p = a.Parameters[0];
        var veBody = new ThayThamSoBieuThuc(b.Parameters[0], p).Visit(b.Body);
        return Expression.Lambda<Func<T, bool>>(Expression.OrElse(a.Body, veBody), p);
    }

    private sealed class ThayThamSoBieuThuc(ParameterExpression tu, ParameterExpression den) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == tu ? den : base.VisitParameter(node);
    }

    /// <summary>Các loại entity đã khai báo phạm vi (dùng cho test).</summary>
    public static IReadOnlyCollection<Type> LoaiDaKhaiBao => Bang.Keys;

    internal sealed record ScopeSelector<T>(
        Expression<Func<T, long>> CoSo,
        Expression<Func<T, long?>>? Khoa,
        Expression<Func<T, long?>>? BoMon);

    private static ScopeSelector<T> S<T>(
        Expression<Func<T, long>> coSo,
        Expression<Func<T, long?>>? khoa = null,
        Expression<Func<T, long?>>? boMon = null) => new(coSo, khoa, boMon);

    private static readonly Dictionary<Type, object> Bang = new()
    {
        // ----- Danh mục tổ chức -----
        [typeof(CoSo)] = S<CoSo>(x => x.Id),
        [typeof(Khoa)] = S<Khoa>(x => x.CoSoId, x => x.Id),
        [typeof(BoMon)] = S<BoMon>(x => x.Khoa.CoSoId, x => x.KhoaId, x => x.Id),
        [typeof(ChuongTrinhDaoTao)] = S<ChuongTrinhDaoTao>(x => x.Khoa.CoSoId, x => x.KhoaId),
        [typeof(CTDTHocPhan)] = S<CTDTHocPhan>(x => x.CTDT.Khoa.CoSoId, x => x.CTDT.KhoaId),
        [typeof(ThamSoBoMon)] = S<ThamSoBoMon>(x => x.BoMon.Khoa.CoSoId, x => x.BoMon.KhoaId, x => x.BoMonId),
        [typeof(ThamSoDaoVan)] = S<ThamSoDaoVan>(x => x.Khoa.CoSoId, x => x.KhoaId),

        // ----- Bảng GỐC có CoSoId -----
        [typeof(GiangVien)] = S<GiangVien>(x => x.CoSoId, x => x.BoMon.KhoaId, x => x.BoMonId),
        // SV thuộc khoa quản lý CTĐT; SV không gắn bộ môn → phạm vi chỉ-bộ-môn không thấy SV qua bộ lọc này
        // (Trưởng BM thấy SV qua vai trò trên từng SV – PhanCong).
        [typeof(SinhVien)] = S<SinhVien>(x => x.CoSoId, x => x.CTDT.KhoaId),
        [typeof(SVTrongDot)] = S<SVTrongDot>(x => x.CoSoId, x => x.CTDT.KhoaId),
        [typeof(DotDATN)] = S<DotDATN>(x => x.CoSoId),
        [typeof(HoiDong)] = S<HoiDong>(x => x.CoSoId, x => x.KhoaId),
        [typeof(PhongBaoVe)] = S<PhongBaoVe>(x => x.CoSoId),
        [typeof(LichHocKy)] = S<LichHocKy>(x => x.CoSoId),
        [typeof(QuyetDinh)] = S<QuyetDinh>(x => x.CoSoId),

        // ----- Bảng CON: lọc qua bảng gốc -----
        [typeof(DeTai)] = S<DeTai>(x => x.Dot.CoSoId, x => x.BoMon.KhoaId, x => x.BoMonId),
        [typeof(MocTienDo)] = S<MocTienDo>(x => x.Dot.CoSoId),
        [typeof(PhanCong)] = S<PhanCong>(x => x.SVTrongDot.CoSoId, x => x.SVTrongDot.CTDT.KhoaId),
        [typeof(DonTu)] = S<DonTu>(x => x.SVTrongDot.CoSoId, x => x.SVTrongDot.CTDT.KhoaId),
        [typeof(HoSoLiemChinh)] = S<HoSoLiemChinh>(x => x.SVTrongDot.CoSoId, x => x.SVTrongDot.CTDT.KhoaId),
        [typeof(LuotDayXet)] = S<LuotDayXet>(x => x.Dot.CoSoId),
        [typeof(PhienBanQuyen)] = S<PhienBanQuyen>(x => x.SVTrongDot.CoSoId, x => x.SVTrongDot.CTDT.KhoaId),
        [typeof(BaoCaoTienDo)] = S<BaoCaoTienDo>(x => x.SVTrongDot.CoSoId, x => x.SVTrongDot.CTDT.KhoaId),
        [typeof(DiemDATN)] = S<DiemDATN>(x => x.SVTrongDot.CoSoId, x => x.SVTrongDot.CTDT.KhoaId),
        [typeof(ThanhVienHoiDong)] = S<ThanhVienHoiDong>(x => x.HoiDong.CoSoId, x => x.HoiDong.KhoaId),
        [typeof(LichBaoVe)] = S<LichBaoVe>(x => x.HoiDong.CoSoId, x => x.HoiDong.KhoaId),
        [typeof(PhieuDiem)] = S<PhieuDiem>(x => x.LichBaoVe.HoiDong.CoSoId, x => x.LichBaoVe.HoiDong.KhoaId),
    };
}
