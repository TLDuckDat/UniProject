using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;

namespace Upm.Api.IntegrationTests.PhanQuyen;

/// <summary>
/// Phần 15.2 · Mọi endpoint phải thuộc MỘT trong các nhóm: có phân quyền khai báo (<c>[CoQuyen]</c>, policy),
/// công khai có chủ đích (<c>[AllowAnonymous]</c>), chỉ cần đăng nhập và phạm vi kiểm trong service (đã rà soát),
/// hoặc nằm trong <see cref="NoChoRaSoat"/> (nợ bảo mật đã ghi nhận trong PROGRESS, chưa rà soát).
/// Endpoint mới không thuộc nhóm nào sẽ làm test đỏ. Danh sách nợ chỉ được THU HẸP khi rà soát xong.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class EndpointPhanQuyenTests(UpmApiFactory factory)
{
    /// <summary>Đã rà soát: chỉ cần đăng nhập, phạm vi dữ liệu kiểm trong service (chính chủ, thành viên HĐ, hoặc danh sách rỗng).</summary>
    private static readonly HashSet<string> ChiCanDangNhap =
    [
        "lichBaoVeCuaToi",        // lịch của các HĐ mà người dùng là thành viên còn hiệu lực
        "lichBaoVeCuaSv",         // lịch của chính SV đang đăng nhập
        "phieuCuaToi",            // phiếu của chính thành viên
        "phieuTinhTrang",         // chỉ đếm, không lộ điểm (kiểm thành viên HĐ trong service)
        "phieuLuu",               // thành viên có mặt của HĐ đang mở
        "phieuNop",
        "phieuNhapHo",            // Thư ký của HĐ
        "bienBanLay",             // thành viên HĐ của buổi
        "bienBanLap",             // Thư ký của HĐ
        "bienBanXacNhan",         // Chủ tịch của HĐ
        "lichBaoVeNopMinhChung",  // SV chính chủ của lịch
        "lichBaoVeMinhChungVang", // tệp: ITruyCapTepService kiểm quyền theo lịch
        "phucKhaoTao",            // SV chính chủ của hồ sơ
        "svLamLai",               // (đổi tên thành dang-ky-lam-lai) SV chính chủ
        "hoiDongMoPhien",         // quyền HĐ kiểm trong MoPhienService (Chủ tịch/Thư ký của chính HĐ, PĐT, Giáo vụ)
        "tepTai",                 // tải tệp: ITruyCapTepService kiểm quyền theo đối tượng sở hữu tệp
    ];

    /// <summary>
    /// NỢ BẢO MẬT (ghi nhận Phần 15.2): endpoint chỉ kiểm đăng nhập mà chưa rõ phạm vi/quyền có được kiểm trong service hay không.
    /// Danh sách chỉ được thu hẹp sau khi rà soát từng endpoint. KHÔNG thêm endpoint mới vào đây.
    /// </summary>
    private static readonly HashSet<string> NoChoRaSoat =
    [
        "api/v1/de-tai",
        "api/v1/de-tai/dot",
        "api/v1/de-tai/bo-mon",
        "api/v1/svtrongdot/{id:long}/quyen/lich-su",
        "api/v1/svtrongdot/{id:long}/dao-van/nhap-tay",
        "api/v1/svtrongdot/{id:long}/dao-van/cau-hinh",
        "api/v1/svtrongdot/{id:long}/kiem-tra-bao-ve",
        "api/v1/svtrongdot/{id:long}/ban-bao-ve",
        "api/v1/quyen/{id:long}/tai",
        "api/v1/tien-do/moc",
        "api/v1/tien-do/moc/{id:long}",
        "api/v1/tien-do/don",
        "api/v1/tien-do/don/{id:long}/duyet",
        "api/v1/tien-do/thong-bao",
        "api/v1/tien-do/thong-bao/{id:long}/doc",
        "api/v1/svtrongdot/{id:long}/phieu-giao-nhiem-vu",
        "api/v1/svtrongdot/{id:long}/phieu-giao-nhiem-vu/pdf",
        "api/v1/workflow/dinh-nghia",
        "api/v1/svtrongdot/{id:long}/lich-su-trang-thai",
        "api/v1/svtrongdot/{id:long}/chuyen-hop-le",
        "api/v1/svtrongdot/{id:long}/chuyen-trang-thai",
        "api/v1/svtrongdot/{id:long}/lam-lai",
    ];

    [Fact]
    public void Moi_endpoint_thuoc_mot_nhom_da_khai_bao_va_khong_them_nop_bao_mat_moi()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();
        var chuaPhanLoai = new List<string>();
        foreach (var e in endpoints)
        {
            if (e.Metadata.GetMetadata<IAllowAnonymous>() is not null) continue;
            if (e.Metadata.GetOrderedMetadata<IAuthorizeData>().Count > 0) continue;
            var ten = e.Metadata.GetMetadata<EndpointNameMetadata>()?.EndpointName;
            if (ten is not null && ChiCanDangNhap.Contains(ten)) continue;
            if (NoChoRaSoat.Contains(e.RoutePattern.RawText ?? "")) continue;
            chuaPhanLoai.Add($"{e.RoutePattern.RawText} [{ten ?? "(không tên)"}]");
        }
        Assert.True(chuaPhanLoai.Count == 0,
            "Endpoint mới thiếu phân quyền rõ ràng (khai báo [CoQuyen] hoặc rà soát và thêm vào ChiCanDangNhap):\n" + string.Join("\n", chuaPhanLoai));
    }
}
