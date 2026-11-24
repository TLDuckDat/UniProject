using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.HoiDongBaoVe;
using Upm.Domain.Enums;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.BaoVe;

/// <summary>
/// Phần 12.1 · Phiếu điểm: chỉ thành viên CÓ MẶT khi phiên đã mở; nộp cần nhận xét (E09) và khóa; không xem phiếu người khác;
/// Thư ký nhập hộ có cờ NhapHo (E11). Kịch bản đợt, Hội đồng và lịch dựng như <see cref="MoPhienTests"/>.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class ChamDiemTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Phieu_chi_nhap_khi_mo_phien_nop_can_nhan_xet_va_khoa_sau_khi_nop()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var lichId = await LichCuaHdAsync(hd.Id);
        var uv = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.UyVien);
        var uvClient = await lt.Login(await MaGvAsync(uv.GiangVienId));
        var phieuUrl = $"/api/v1/lich-bao-ve/{lichId}/phieu/cua-toi";

        // Phiên chưa mở: chưa nhập được điểm.
        await LichBaoVeTests.AssertLoiAsync(
            await uvClient.PutAsJsonAsync(phieuUrl, new LuuPhieuDiemRequest(8.5m, "Trình bày rõ"), Json, Ct), "UPM_HOI_DONG_CHUA_MO_PHIEN");

        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd)), Json, Ct));

        // Thành viên có mặt nhập điểm, chưa nộp thì chưa bị khóa.
        var luu = await lt.Doc<PhieuDiemItem>(await uvClient.PutAsJsonAsync(phieuUrl, new LuuPhieuDiemRequest(8.5m, ""), Json, Ct));
        Assert.Equal(8.5m, luu.Diem);
        Assert.False(luu.DaNop);

        // E09 (BA): điểm dưới ngưỡng đạt 5,5 hoặc có cờ "SV không giải trình được số liệu" → bắt buộc nhận xét khi nộp.
        await lt.Doc<PhieuDiemItem>(await uvClient.PutAsJsonAsync(phieuUrl, new LuuPhieuDiemRequest(4.0m, ""), Json, Ct));
        await LichBaoVeTests.AssertLoiAsync(await uvClient.PostAsync($"{phieuUrl}/nop", null, Ct), "UPM_E09_THIEU_NHAN_XET");
        await lt.Doc<PhieuDiemItem>(await uvClient.PutAsJsonAsync(phieuUrl, new LuuPhieuDiemRequest(8.5m, "", true), Json, Ct));
        await LichBaoVeTests.AssertLoiAsync(await uvClient.PostAsync($"{phieuUrl}/nop", null, Ct), "UPM_E09_THIEU_NHAN_XET");

        await lt.Doc<PhieuDiemItem>(await uvClient.PutAsJsonAsync(phieuUrl, new LuuPhieuDiemRequest(8.5m, "Trình bày rõ số liệu"), Json, Ct));
        var nop = await lt.Doc<PhieuDiemItem>(await uvClient.PostAsync($"{phieuUrl}/nop", null, Ct));
        Assert.True(nop.DaNop);

        // Đã nộp: không sửa được, không nộp lại.
        await LichBaoVeTests.AssertLoiAsync(
            await uvClient.PutAsJsonAsync(phieuUrl, new LuuPhieuDiemRequest(9m, "Sửa"), Json, Ct), "UPM_PHIEU_DA_NOP");
        await LichBaoVeTests.AssertLoiAsync(await uvClient.PostAsync($"{phieuUrl}/nop", null, Ct), "UPM_PHIEU_DA_NOP");

        // Thành viên khác không thấy phiếu của người này: chỉ nhận phiếu của chính mình (chưa có → null).
        var chuTich = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ChuTich);
        var ctClient = await lt.Login(await MaGvAsync(chuTich.GiangVienId));
        // Chưa có phiếu của chính mình → 204 (không có nội dung), không phải phiếu của người khác.
        Assert.Equal(HttpStatusCode.NoContent, (await ctClient.GetAsync(phieuUrl, Ct)).StatusCode);

        // Tình trạng chỉ đếm: 3 thành viên có mặt, 1 đã nộp.
        var tinhTrang = await lt.Doc<TinhTrangPhieuItem>(await uvClient.GetAsync($"/api/v1/lich-bao-ve/{lichId}/phieu/tinh-trang", Ct));
        Assert.Equal(3, tinhTrang.SoThanhVienCoMat);
        Assert.Equal(1, tinhTrang.SoDaNop);
    }

    [Fact]
    public async Task PDT_mo_phien_va_chot_duoc_nhung_khong_nhap_phieu_diem()
    {
        // BA (13.2/B5): PĐT KHÔNG nhập phiếu điểm; chỉ thành viên Hội đồng có mặt mới chấm.
        var (lt, c, hd) = await ChuanBiAsync();
        var lichId = await LichCuaHdAsync(hd.Id);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd)), Json, Ct));

        await LichBaoVeTests.AssertLoiAsync(await c.Pdt.PutAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/phieu/cua-toi",
            new LuuPhieuDiemRequest(8m, "PĐT nhập thử"), Json, Ct), "UPM_CHI_THANH_VIEN_HOI_DONG");
    }

    [Fact]
    public async Task Thu_ky_nhap_ho_chi_cho_thanh_vien_co_mat_va_nguoi_khong_phai_thu_ky_bi_chan()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var lichId = await LichCuaHdAsync(hd.Id);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd)), Json, Ct));

        var thuKy = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ThuKy);
        var chuTich = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.ChuTich);
        var uv = hd.ThanhViens.Single(t => t.ChucDanh == ChucDanhHoiDong.UyVien);
        var thuKyClient = await lt.Login(await MaGvAsync(thuKy.GiangVienId));
        var uvClient = await lt.Login(await MaGvAsync(uv.GiangVienId));

        // Ủy viên không phải Thư ký: không nhập hộ được.
        await LichBaoVeTests.AssertLoiAsync(await uvClient.PutAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/phieu/{chuTich.Id}/nhap-ho",
            new LuuPhieuDiemRequest(7m, "Nhập hộ"), Json, Ct), "UPM_CHI_THU_KY_NHAP_HO");

        // Thư ký nhập hộ cho Chủ tịch (có mặt, chưa nộp): đánh dấu NhapHo và đã nộp.
        var nhapHo = await lt.Doc<PhieuDiemItem>(await thuKyClient.PutAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/phieu/{chuTich.Id}/nhap-ho",
            new LuuPhieuDiemRequest(7.5m, "Nhập hộ theo biên bản"), Json, Ct));
        Assert.True(nhapHo.NhapHo);
        Assert.True(nhapHo.DaNop);
        Assert.Equal(7.5m, nhapHo.Diem);
    }

    [Fact]
    public async Task Nguoi_khong_phai_thanh_vien_hoi_dong_khong_cham_duoc()
    {
        var (lt, c, hd) = await ChuanBiAsync();
        var lichId = await LichCuaHdAsync(hd.Id);
        await lt.Doc<MoPhienKetQua>(await c.Pdt.PostAsJsonAsync($"/api/v1/hoi-dong/{hd.Id}/mo-phien",
            new MoPhienRequest(ThamDu(hd)), Json, Ct));

        var svClient = await lt.Login("sv.6551019004");
        await LichBaoVeTests.AssertLoiAsync(await svClient.PutAsJsonAsync($"/api/v1/lich-bao-ve/{lichId}/phieu/cua-toi",
            new LuuPhieuDiemRequest(8m, "Không phải thành viên"), Json, Ct), "UPM_CHI_THANH_VIEN_HOI_DONG");
    }

    /// <summary>Mã giảng viên viết thường = tên đăng nhập của tài khoản giảng viên trong dữ liệu mẫu (gv001, gv002…).</summary>
    private async Task<string> MaGvAsync(long giangVienId)
    {
        await using var scope = factory.CreateScope();
        var ma = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().GiangVien
            .Where(x => x.Id == giangVienId).Select(x => x.MaGV).SingleAsync(Ct);
        return ma.ToLowerInvariant();
    }

    private static List<ThamDuRequest> ThamDu(HoiDongItem hd) =>
        hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, true)).ToList();

    private async Task<long> LichCuaHdAsync(long hoiDongId)
    {
        await using var scope = factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<UpmDbContext>().LichBaoVe
            .Where(x => x.HoiDongId == hoiDongId).Select(x => x.Id).FirstAsync(Ct);
    }

    private async Task<(LichBaoVeTests Lt, LichBaoVeTests.Ngu C, HoiDongItem Hd)> ChuanBiAsync()
    {
        var lt = new LichBaoVeTests(factory);
        var c = await lt.ChuanBiAsync(soSV: 1);
        var hd = await lt.TaoHoiDongCoQuyetDinhAsync(c, $"HD-CD-{Guid.NewGuid():N}"[..12], ["GV001", "GV002", "GV003"]);
        var phong = await lt.TaoPhongAsync("CD");
        var ngay = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)).AddDays(7);
        var goiY = await lt.Doc<LichGoiYKetQua>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve/goi-y",
            new CauHinhGoiYRequest([hd.Id], [phong], ngay, 1, 2, 2), Json, Ct));
        await lt.Doc<List<LichBaoVeItem>>(await c.GiaoVu.PostAsJsonAsync($"/api/v1/dot-datn/{c.DotId}/lich-bao-ve",
            new LuuLichBaoVeRequest(goiY.Suats.Select(s => new SuatLichRequest(s.HoiDongId, s.SVTrongDotId, s.PhongBaoVeId,
                s.NgayBaoVe, s.Ca, s.ThuTu)).ToList()), Json, Ct));
        return (lt, c, hd);
    }
}
