using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;

namespace Upm.Api.IntegrationTests.PhanQuyen;

/// <summary>
/// Phần 15.2 · Mọi endpoint phải thuộc MỘT trong các nhóm: có phân quyền khai báo (<c>[CoQuyen]</c>, policy),
/// công khai có chủ đích (<c>[AllowAnonymous]</c>), chỉ cần đăng nhập và phạm vi kiểm trong service (đã rà soát),
/// hoặc nằm trong danh sách đã rà soát (theo tên endpoint, hoặc theo đường dẫn khi endpoint không có tên).
/// Endpoint mới không thuộc nhóm nào sẽ làm test đỏ. Không còn nợ "chưa rà soát" sau Phần 15.2.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class EndpointPhanQuyenTests(UpmApiFactory factory)
{
    /// <summary>Đã rà soát: chỉ cần đăng nhập, phạm vi dữ liệu kiểm trong service (chính chủ, thành viên HĐ, hoặc danh sách rỗng).</summary>
    private static readonly HashSet<string> ChiCanDangNhap =
    [
        "lichBaoVeCuaToi",        // lịch của các HĐ mà người dùng là thành viên còn hiệu lực
        "hoiDongCuaToi",          // HĐ mà người dùng là thành viên còn hiệu lực (GiangVienId hiện tại); không gắn GV → rỗng (HoiDongCuaToiTests)
        "lichBaoVeCuaSv",         // lịch của chính SV đang đăng nhập
        "chuyenVaiTroKetThuc",    // kết thúc đóng vai: chỉ ghi AuditLog khi token có claim chuyen_tu (token của chính phiên đóng vai); token thường → không làm gì
        "svLamLaiKiemTra",        // điều kiện làm lại: LamLaiService.KiemTraAsync kiểm chính chủ; không phải SV chính chủ bị từ chối
        "phieuCuaToi",            // phiếu của chính thành viên
        "phieuTinhTrang",         // chỉ đếm, không lộ điểm (kiểm thành viên HĐ trong service)
        "phieuLuu",               // thành viên có mặt của HĐ đang mở
        "phieuNop",
        "phieuNhapHo",            // Thư ký của HĐ
        "bienBanLay",             // thành viên HĐ của buổi
        "bienBanLap",             // Thư ký của HĐ
        "bienBanXacNhan",         // Chủ tịch của HĐ
        "bienBanPdf",             // PDF biên bản: LayBuoiVaThanhVienAsync (thành viên HĐ còn hiệu lực của buổi)
        "quyenBanCuoiChoGvhd",    // bản cuối chờ GVHD: GiangVienHienTai + PhanCong GVHD còn hiệu lực trong service; không phải GV khác nhận danh sách rỗng
        "lichBaoVeNopMinhChung",  // SV chính chủ của lịch
        "lichBaoVeMinhChungVang", // tệp: ITruyCapTepService kiểm quyền theo lịch
        "tepGioiHan",             // chỉ trả 3 số giới hạn tải tệp (cấu hình), không có dữ liệu nghiệp vụ; FE đọc để kiểm dung lượng trước khi tải
        "phucKhaoTao",            // SV chính chủ của hồ sơ
        "svLamLai",               // (đổi tên thành dang-ky-lam-lai) SV chính chủ
        "hoiDongMoPhien",         // quyền HĐ kiểm trong MoPhienService (Chủ tịch/Thư ký của chính HĐ, PĐT, Giáo vụ)
        "tepTai",                 // tải tệp: ITruyCapTepService kiểm quyền theo đối tượng sở hữu tệp
        // Phần 15.2 (rà soát 22 endpoint cũ, theo tên endpoint):
        "deTaiDanhSach",          // SV: chỉ đề tài đã duyệt; người khác: LocAsync theo cơ sở/khoa (DeTaiService.DanhSachAsync)
        "deTaiDanhSachDot",       // đợt trong cơ sở được phép, hoặc đợt có hồ sơ của chính SV
        "deTaiBoMon",             // CoSoCuaDotAsync: cơ sở được phép, hoặc SV có hồ sơ trong đợt
        "quyenLichSu",            // KiemTraXemHoSoAsync: chính chủ, GVHD/GVĐD còn hiệu lực, PĐT/BM trong cơ sở
        "quyenKiemTraBaoVe",      // KiemTraXemHoSoAsync (như trên)
        "quyenNhapTayDaoVan",     // PĐT/BM + hồ sơ trong phạm vi (HoSoTrongPhamViAsync: cơ sở cho PĐT, bộ môn cho BM); ngoài phạm vi → UPM_DOT_HO_SO_NOT_FOUND
        "quyenCauHinhDaoVan",     // như trên
        "quyenDanhDauBanBaoVe",   // như trên, cộng D13 (GVĐD đã đồng ý)
        "quyenTaiPhienBan",       // ITruyCapTepService.KiemTraTruyCapAsync: nhánh PhienBanQuyen.FileId
        "tienDoMocDanhSach",      // KiemTraTruyCapDotAsync
        "tienDoMocCapNhat",       // DotQuanLy/PhanCong trong cơ sở được phép (CapNhatMocAsync)
        "tienDoDonDanhSach",      // theo GV hoặc khoa (DanhSachDonAsync)
        "tienDoDuyetDon",         // BM: đơn trong phạm vi bộ môn (BA 15.2); GVHD cho đơn gia hạn: KiemTraLaGvhdAsync
        "thongBaoDanhSach",       // theo TaiKhoanId hiện tại
        "thongBaoDaDoc",          // theo TaiKhoanId hiện tại
        "phieuGiaoLay",           // KiemTraXemHoSoAsync (chính chủ, GVHD, PĐT/BM trong cơ sở)
        "phieuGiaoPdf",           // dùng LayPhieuAsync (như trên)
        "phieuGiaoLuu",           // LayHoSoAsync (phạm vi) + KiemTraLaGvhdAsync: chỉ GVHD còn hiệu lực lập phiếu
    ];

    /// <summary>
    /// Endpoint KHÔNG có tên (WorkflowController) đã rà soát, khai báo theo đường dẫn. Mỗi đường dẫn chỉ có đúng một method.
    /// </summary>
    private static readonly HashSet<string> ChiCanDangNhapTheoDuongDan =
    [
        "api/v1/workflow/dinh-nghia",                     // định nghĩa tĩnh T01–T22 (DATNWorkflow.DinhNghia), không có dữ liệu hồ sơ
        "api/v1/svtrongdot/{id:long}/lich-su-trang-thai", // WorkflowRepository.LayLichSuAsync: LocAsync theo cơ sở/khoa
        "api/v1/svtrongdot/{id:long}/chuyen-hop-le",      // LayHoSoBatBuocAsync: phạm vi + GV còn hiệu lực trên hồ sơ
        "api/v1/svtrongdot/{id:long}/chuyen-trang-thai",  // cùng LayHoSoBatBuocAsync; DATNWorkflow.Transition kiểm quyền từng chuyển
        "api/v1/svtrongdot/{id:long}/lam-lai",            // PĐT/QTHT; đợt mới cùng cơ sở với hồ sơ cũ và trong quyền cơ sở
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
            if (ChiCanDangNhapTheoDuongDan.Contains(e.RoutePattern.RawText ?? "")) continue;
            chuaPhanLoai.Add($"{e.RoutePattern.RawText} [{ten ?? "(không tên)"}]");
        }
        Assert.True(chuaPhanLoai.Count == 0,
            "Endpoint mới thiếu phân quyền rõ ràng (khai báo [CoQuyen] hoặc rà soát và thêm vào ChiCanDangNhap):\n" + string.Join("\n", chuaPhanLoai));
    }
}
