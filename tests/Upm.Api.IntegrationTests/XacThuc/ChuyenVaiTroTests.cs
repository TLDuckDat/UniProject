using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Upm.Api.IntegrationTests.Infrastructure;
using Upm.Application.XacThuc;
using Upm.Domain.Common;
using Upm.Domain.Enums;
using Upm.Domain.PhanQuyen;
using Upm.Infrastructure.Identity;
using Upm.Infrastructure.Persistence;

namespace Upm.Api.IntegrationTests.XacThuc;

/// <summary>
/// Quản trị chuyển vai trò để kiểm thử chức năng: token đóng vai mang ĐÚNG quyền của tài khoản đích (API kiểm thật), có
/// AuditLog bắt đầu/kết thúc, không đóng vai lồng/Quản trị khác/chính mình, cookie phiên Quản trị giữ nguyên để quay về.
/// </summary>
[Collection(SharedApiFixture.Name)]
public sealed class ChuyenVaiTroTests(UpmApiFactory factory)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Quan_tri_dong_vai_Giao_vu_co_dung_quyen_Giao_vu_ghi_audit_va_quay_ve_duoc()
    {
        var (admin, adminToken, refreshAdmin) = await factory.DangNhapAsync("admin", Ct);

        var ungVien = await Doc<List<ChuyenVaiTroUngVienItem>>(await admin.GetAsync("/api/v1/auth/chuyen-vai-tro/ung-vien?vaiTro=GiaoVu", Ct));
        var gv = Assert.Single(ungVien, x => x.TenDangNhap == "giaovu.ct.hn");
        Assert.All(ungVien, x => Assert.DoesNotContain(x.VaiTro, v => v.MaVaiTro == VaiTroMa.QuanTri));

        var dongVai = await Doc<TokenResponse>(await admin.PostAsJsonAsync("/api/v1/auth/chuyen-vai-tro",
            new ChuyenVaiTroRequest(gv.TaiKhoanId), Json, Ct));
        Assert.Equal("giaovu.ct.hn", dongVai.NguoiDung.TenDangNhap);
        Assert.Contains(Quyen.LichBaoVeQuanLy, dongVai.NguoiDung.Quyen);
        Assert.DoesNotContain(Quyen.TaiKhoanQuanLy, dongVai.NguoiDung.Quyen);

        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", dongVai.AccessToken);
        // API kiểm quyền THẬT của Giáo vụ: vào được danh sách đợt, không vào được quản lý tài khoản của Quản trị.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/dot-datn", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/tai-khoan/quan-ly", Ct)).StatusCode);
        Assert.Equal("giaovu.ct.hn", (await Doc<NguoiDungResponse>(await client.GetAsync("/api/v1/auth/me", Ct))).TenDangNhap);
        // Không chuyển tiếp từ phiên đóng vai (Giáo vụ không có quyền chuyển vai trò).
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/auth/chuyen-vai-tro",
            new ChuyenVaiTroRequest(adminToken.NguoiDung.Id), Json, Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync("/api/v1/auth/chuyen-vai-tro/ket-thuc", null, Ct)).StatusCode);

        // Quay về: cookie phiên Quản trị không đổi → làm mới phiên trả lại Quản trị.
        using var lamMoi = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        lamMoi.Headers.Add("Cookie", $"upm_rt={refreshAdmin}");
        var veQuanTri = await Doc<TokenResponse>(await factory.CreateRawClient().SendAsync(lamMoi, Ct));
        Assert.Equal("admin", veQuanTri.NguoiDung.TenDangNhap);
        Assert.Contains(Quyen.HeThongChuyenVaiTro, veQuanTri.NguoiDung.Quyen);

        await using var scope = factory.CreateScope();
        var audit = await scope.ServiceProvider.GetRequiredService<UpmDbContext>().AuditLog.AsNoTracking()
            .Where(x => x.LoaiDoiTuong == ChuyenVaiTroService.LoaiDoiTuongAudit && x.DoiTuongId == gv.TaiKhoanId
                && x.NguoiDungId == adminToken.NguoiDung.Id)
            .OrderByDescending(x => x.Id).Take(2).Select(x => x.HanhDong).ToListAsync(Ct);
        Assert.Equal([HanhDongAudit.Delete, HanhDongAudit.Insert], audit); // KetThuc, BatDau
    }

    [Fact]
    public async Task Khong_dong_vai_chinh_minh()
    {
        var (admin, adminToken, _) = await factory.DangNhapAsync("admin", Ct);
        var res = await admin.PostAsJsonAsync("/api/v1/auth/chuyen-vai-tro", new ChuyenVaiTroRequest(adminToken.NguoiDung.Id), Json, Ct);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, res.StatusCode);
        Assert.Equal("UPM_CHUYEN_VAI_TRO_CHINH_MINH", JsonDocument.Parse(await res.Content.ReadAsStringAsync(Ct)).RootElement.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("pdt.hn")]
    [InlineData("giaovu.ct.hn")]
    [InlineData("sv.65hn005")]
    public async Task Ngoai_Quan_tri_bi_chan_403(string tk)
    {
        var (client, _, _) = await factory.DangNhapAsync(tk, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/auth/chuyen-vai-tro/ung-vien", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/auth/chuyen-vai-tro", new ChuyenVaiTroRequest(1), Json, Ct)).StatusCode);
    }

    [Fact]
    public async Task Ket_thuc_bang_token_thuong_khong_ghi_audit()
    {
        var (admin, adminToken, _) = await factory.DangNhapAsync("admin", Ct);
        int Dem(UpmDbContext db) => db.AuditLog.Count(x => x.LoaiDoiTuong == ChuyenVaiTroService.LoaiDoiTuongAudit && x.NguoiDungId == adminToken.NguoiDung.Id);
        int truoc;
        await using (var s = factory.CreateScope()) truoc = Dem(s.ServiceProvider.GetRequiredService<UpmDbContext>());
        Assert.Equal(HttpStatusCode.NoContent, (await admin.PostAsync("/api/v1/auth/chuyen-vai-tro/ket-thuc", null, Ct)).StatusCode);
        await using (var s = factory.CreateScope()) Assert.Equal(truoc, Dem(s.ServiceProvider.GetRequiredService<UpmDbContext>()));
    }

    [Fact]
    public async Task Co_tat_thi_tu_choi_voi_ma_ro_rang()
    {
        await factory.SeedAsync(Ct);
        await using var scope = factory.CreateScope();
        var tat = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["QuanTri:ChoPhepChuyenVaiTro"] = "false",
        }).Build();
        var service = ActivatorUtilities.CreateInstance<ChuyenVaiTroService>(scope.ServiceProvider, (IConfiguration)tat);
        Assert.False(service.DuocBat);
        var ex = await Assert.ThrowsAsync<DomainException>(() => service.BatDauAsync(2, dangDongVai: false, Ct));
        Assert.Equal("UPM_CHUYEN_VAI_TRO_TAT", ex.Code);
    }

    private static async Task<T> Doc<T>(HttpResponseMessage res)
    {
        var body = await res.Content.ReadAsStringAsync(Ct);
        Assert.True(res.IsSuccessStatusCode, $"HTTP {(int)res.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, Json)!;
    }
}
