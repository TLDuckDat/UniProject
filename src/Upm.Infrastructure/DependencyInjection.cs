using Upm.Domain.Rules;
using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Upm.Application.DeTaiPhanCong;
using Upm.Application.QuyenDocDuyet;
using Upm.Application.TienDo;
using Upm.Application.Abstractions;
using Upm.Application.PhanQuyen;
using Upm.Application.TraCuuSinhVien;
using Upm.Application.XacThuc;
using Upm.Application.Workflow;
using Upm.Application.DongBo;
using Upm.Application.DanhMuc;
using Upm.Application.RuleSets;
using Upm.Domain.Entities;
using Upm.Infrastructure.Identity;
using Upm.Infrastructure.Queries;
using Upm.Infrastructure.Persistence;
using Upm.Infrastructure.Persistence.Interceptors;
using Upm.Infrastructure.Persistence.Seed;
using Upm.Infrastructure.Time;
using Upm.Infrastructure.Workflow;
using Upm.Infrastructure.Importing;

namespace Upm.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "Upm";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IClock, SystemClock>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddSingleton<Upm.Application.TienDo.IPdfRenderer, Upm.Infrastructure.Pdf.MigraDocPdfRenderer>();
        services.AddScoped<Upm.Application.Files.ITruyCapTepService, Upm.Infrastructure.Files.TruyCapTepService>();
        services.AddScoped<Upm.Application.Files.ITepTaiLenService, Upm.Infrastructure.Files.TepTaiLenService>();
        services.AddScoped<Upm.Application.Workflow.IXetBaoVeHoSoQuery, Upm.Infrastructure.Workflow.XetBaoVeHoSoQuery>();
        services.AddScoped<IAuditContext, AuditContext>();
        services.AddScoped<AuditFieldsInterceptor>();
        services.AddScoped<AuditLogInterceptor>();
        services.AddScoped<DevDataSeeder>();
        services.AddScoped<Utc2CnttDataSeeder>();
        services.AddScoped<Upm.Infrastructure.Persistence.Seed.Demo.DemoDataSeeder>();
        services.AddScoped<Upm.Infrastructure.Persistence.Seed.Demo.DemoCnttSeeder>();
        services.AddScoped<Upm.Infrastructure.Persistence.Seed.Demo.DemoCnttBoSungSeeder>();

        // Xác thực & phân quyền
        services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.SectionName)
            .Validate(o => System.Text.Encoding.UTF8.GetByteCount(o.SigningKey) >= 32, "Jwt:SigningKey phải dài tối thiểu 32 byte.")
            .ValidateOnStart();
        services.AddOptions<XacThucOptions>().BindConfiguration(XacThucOptions.SectionName);
        services.AddMemoryCache();
        services.AddScoped<DangNhapSaiTracker>();
        services.AddSingleton<IPasswordHasher<TaiKhoan>, PasswordHasher<TaiKhoan>>();
        services.AddScoped<TokenService>();
        services.AddScoped<IXacThucService, XacThucService>();
        services.AddScoped<IQuyenHienTai, QuyenHienTai>();
        services.AddScoped<IScopeFilter, ScopeFilter>();
        services.AddScoped<IQuyenTrenSV, QuyenTrenSV>();

        // Truy vấn
        services.AddScoped<ISinhVienQueries, SinhVienQueries>();
        services.AddScoped<IWorkflowRepository, WorkflowRepository>();
        services.AddScoped<IDotDATNService, DotDATNService>();
        services.AddScoped<IXetGiaoBatchRunner, XetGiaoBatchRunner>();
        services.AddScoped<IXetBaoVeBatchRunner, XetBaoVeBatchRunner>();
        // Lịch học kỳ là DỮ LIỆU (bảng LichHocKy theo cơ sở), không còn đọc từ appsettings.
        services.AddScoped<Upm.Infrastructure.LichHocKyDaoTao.LichHocKyService>();
        services.AddScoped<Upm.Application.LichHocKyDaoTao.ILichHocKyService>(sp => sp.GetRequiredService<Upm.Infrastructure.LichHocKyDaoTao.LichHocKyService>());
        services.AddScoped<Upm.Application.LichHocKyDaoTao.ILichHocKyNguon>(sp => sp.GetRequiredService<Upm.Infrastructure.LichHocKyDaoTao.LichHocKyService>());
        services.AddScoped<XetGiaoDotHangfireJob>();
        services.AddScoped<XetBaoVeDotHangfireJob>();
        services.AddScoped<IXetBaoVeJobScheduler, XetBaoVeJobScheduler>();
        services.AddScoped<XetBaoVeHangNgayHangfireJob>();
        services.AddScoped<ThongBaoHoSoService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.IMoPhienService, Upm.Infrastructure.HoiDongBaoVe.MoPhienService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.IChamDiemService, Upm.Infrastructure.HoiDongBaoVe.ChamDiemService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.IDiemBuE07Service, Upm.Infrastructure.HoiDongBaoVe.DiemBuE07Service>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.IBienBanService, Upm.Infrastructure.HoiDongBaoVe.BienBanService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.IChotDiemService, Upm.Infrastructure.HoiDongBaoVe.ChotDiemService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.ISuaDiemSauChotService, Upm.Infrastructure.HoiDongBaoVe.SuaDiemSauChotService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.IPhucKhaoService, Upm.Infrastructure.HoiDongBaoVe.PhucKhaoService>();
        services.AddScoped<Upm.Application.TotNghiep.IXetTotNghiepService, Upm.Infrastructure.TotNghiep.XetTotNghiepService>();
        services.AddScoped<Upm.Application.TotNghiep.ILamLaiService, Upm.Infrastructure.TotNghiep.LamLaiService>();
        services.AddScoped<Upm.Application.ThongKe.IThongKeService, Upm.Infrastructure.ThongKe.ThongKeService>();
        services.AddScoped<Upm.Application.Excel.IXuatExcelService, Upm.Infrastructure.Excel.XuatExcelService>();
        services.AddScoped<Upm.Application.DanhMucPhong.IPhongBaoVeService, Upm.Infrastructure.DanhMucPhong.PhongBaoVeService>();
        services.AddScoped<Upm.Infrastructure.TienDo.EmailChoService>();
        services.AddScoped<Upm.Infrastructure.TienDo.GuiLaiEmailHangfireJob>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.IHoiDongService, Upm.Infrastructure.HoiDongBaoVe.HoiDongService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.ILichBaoVeService, Upm.Infrastructure.HoiDongBaoVe.LichBaoVeService>();
        services.AddScoped<Upm.Application.HoiDongBaoVe.ICaBaoVeService, Upm.Infrastructure.HoiDongBaoVe.CaBaoVeService>();
        services.AddScoped<IXetGiaoJobScheduler, XetGiaoJobScheduler>();
        services.AddScoped<IDeTaiService, Upm.Infrastructure.DeTaiPhanCong.DeTaiService>();
        // UC-3a: tiến độ, phiếu giao nhiệm vụ, nhắc việc, lưu file, email
        services.AddScoped<ITienDoService, Upm.Infrastructure.TienDo.TienDoService>();
        services.AddScoped<Upm.Application.DonTuTongQuat.IDonTuTongQuatService, Upm.Infrastructure.DonTuTongQuat.DonTuTongQuatService>();
        services.AddScoped<Upm.Application.DonTuTongQuat.IHieuLucDonTu, Upm.Infrastructure.DonTuTongQuat.GiaHanHieuLuc>();
        services.AddScoped<Upm.Application.DonTuTongQuat.IHieuLucDonTu, Upm.Infrastructure.DonTuTongQuat.XinDungHieuLuc>();
        services.AddScoped<Upm.Application.DonTuTongQuat.IHieuLucDonTu, Upm.Infrastructure.DonTuTongQuat.TamDungHieuLuc>();
        services.AddScoped<Upm.Application.QuyetDinhQuanLy.IQuyetDinhQuanLyService, Upm.Infrastructure.QuyetDinhQuanLy.QuyetDinhQuanLyService>();
        services.AddScoped<Upm.Application.LiemChinh.IHoSoLiemChinhService, Upm.Infrastructure.LiemChinh.HoSoLiemChinhService>();
        services.AddScoped<INhacViecService, Upm.Infrastructure.TienDo.NhacViecService>();
        services.AddScoped<Upm.Infrastructure.TienDo.NhacViecHangfireJob>();
        services.AddSingleton<IFileStorage, Upm.Infrastructure.TienDo.LocalFileStorage>();
        services.AddScoped<IEmailSender, Upm.Infrastructure.TienDo.SmtpEmailSender>();
        services.AddScoped<Upm.Application.XacThuc.IChuyenVaiTroService, Upm.Infrastructure.Identity.ChuyenVaiTroService>();
        // SMTP (v1.0.1): chế độ bảo mật + đăng nhập; production kiểm khi khởi động (thiếu Smtp:Host, mật khẩu qua kênh không mã hóa…).
        services.AddOptions<Upm.Infrastructure.TienDo.SmtpOptions>()
            .BindConfiguration(Upm.Infrastructure.TienDo.SmtpOptions.Section)
            .ValidateOnStart();
        services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<Upm.Infrastructure.TienDo.SmtpOptions>,
            Upm.Infrastructure.TienDo.SmtpOptionsValidator>();
        services.AddOptions<Upm.Infrastructure.TienDo.TepOptions>()
            .BindConfiguration(Upm.Infrastructure.TienDo.TepOptions.Section)
            .ValidateOnStart();
        services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<Upm.Infrastructure.TienDo.TepOptions>,
            Upm.Infrastructure.TienDo.TepOptionsValidator>();

        // UC-3b: nộp quyển, ý kiến, đọc duyệt, đạo văn (giả lập), bảo vệ
        services.AddScoped<IQuyenService, Upm.Infrastructure.QuyenDocDuyet.QuyenService>();
        services.AddSingleton<IPlagiarismChecker, Upm.Infrastructure.QuyenDocDuyet.SimulatedPlagiarismChecker>();
        services.AddOptions<Upm.Infrastructure.QuyenDocDuyet.QuyenOptions>().BindConfiguration(Upm.Infrastructure.QuyenDocDuyet.QuyenOptions.Section);
        services.AddScoped<IQldtGateway, QldtGateway>();
        services.AddScoped<IDanhMucService, DanhMucService>();
        services.AddScoped<ITaiKhoanQuanLyService, TaiKhoanQuanLyService>();
        services.AddScoped<IRuleSetService, RuleSetService>();

        // Đọc connection string lúc resolve (không đọc lúc đăng ký) để integration test ghi đè được cấu hình.
        // Thứ tự interceptor: điền NgayTao/NgaySua trước, rồi mới chụp giá trị cho AuditLog.
        services.AddDbContext<UpmDbContext>((sp, options) => options
            .UseSqlServer(GetConnectionString(sp))
            .AddInterceptors(
                sp.GetRequiredService<AuditFieldsInterceptor>(),
                sp.GetRequiredService<AuditLogInterceptor>()));

        services.AddHealthChecks()
            .AddDbContextCheck<UpmDbContext>("database", tags: ["db"]);

        // Hangfire: storage SQL Server (schema HangFire trong cùng database). Chưa có job ở Phần 1.
        services.AddHangfire((sp, config) => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseFilter(new XetGiaoJobMetadataFilter())
            .UseFilter(new XetBaoVeJobMetadataFilter())
            .UseSqlServerStorage(
                () => new SqlConnection(GetConnectionString(sp)),
                new SqlServerStorageOptions
                {
                    SchemaName = "HangFire",
                    PrepareSchemaIfNecessary = true,
                }));
        services.AddHangfireServer(options => options.ServerName = $"upm-{Environment.MachineName}");

        return services;
    }

    private static string GetConnectionString(IServiceProvider sp) =>
        sp.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
        ?? throw new InvalidOperationException($"Thiếu connection string \"{ConnectionStringName}\".");
}
