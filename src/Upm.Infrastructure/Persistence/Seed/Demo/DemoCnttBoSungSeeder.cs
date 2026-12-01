using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Upm.Application.Abstractions;
using Upm.Application.DanhMucPhong;
using Upm.Application.DeTaiPhanCong;
using Upm.Application.DonTuTongQuat;
using Upm.Application.Files;
using Upm.Application.HoiDongBaoVe;
using Upm.Application.LiemChinh;
using Upm.Application.QuyenDocDuyet;
using Upm.Application.QuyetDinhQuanLy;
using Upm.Application.TienDo;
using Upm.Application.TotNghiep;
using Upm.Application.Workflow;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;

namespace Upm.Infrastructure.Persistence.Seed.Demo;

/// <summary>
/// Bổ sung dữ liệu trình diễn toàn diện trên bộ UTC2 CNTT (bật cùng <c>Seed:DemoCntt = true</c>, chỉ Development):
/// phủ đầy đủ 17 trạng thái <see cref="TrangThaiSVTrongDot"/>, các ngoại lệ A01–G06, test biên T01–T18,
/// 3 đợt (đợt cũ <c>DATN-T03-2026</c> đã đóng, đợt chính <c>DATN-T10-2026</c>, đợt kế <c>DATN-T03-2027</c>),
/// Hội đồng trực tuyến (E08) + thay TV (E04) + kỷ luật E12, Hội đồng nháp, Hội đồng chốt E09/E10/E11/F02/F03/F05/F06/F07,
/// và xét tốt nghiệp G01–G06. Idempotent qua mốc <see cref="DauHoanTat"/>.
/// </summary>
public sealed class DemoCnttBoSungSeeder(
    UpmDbContext db,
    IServiceScopeFactory scopes,
    IHttpContextAccessor accessor,
    IClock clock,
    IPasswordHasher<TaiKhoan> hasher,
    ILogger<DemoCnttBoSungSeeder> logger)
{
    internal const string DauHoanTat = "QD015";
    public const string MaDotCu = "DATN-T03-2026";

    private readonly SeedActor _dong = new(accessor, scopes);
    private string _hashChung = string.Empty;
    private long _coSoId;
    private long _khoaCnttId;
    private long _bmCnttId;
    private long _ctdtCnttId;
    private long _ctdtThayTheId;
    private Dictionary<string, HocPhan> _hocPhan = [];
    private List<BangDiem> _bangDiemMau = [];
    private Dictionary<string, long> _vaiTro = [];
    private NguoiThucHien _pdt = null!;
    private NguoiThucHien _tbmCntt = null!;
    private NguoiThucHien _ldkCntt = null!;
    private NguoiThucHien _giaoVu = null!;
    private NguoiThucHien _thuVien = null!;

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await db.DotDATN.AnyAsync(x => x.MaDot == DemoCnttSeeder.MaDot, ct))
        {
            return;
        }

        if (await db.QuyetDinh.AnyAsync(x => x.SoQuyetDinh == DauHoanTat, ct))
        {
            logger.LogInformation("Đã có bộ dữ liệu CNTT bổ sung – bỏ qua.");
            return;
        }

        if (await db.DotDATN.AnyAsync(x => x.MaDot == MaDotCu, ct))
        {
            throw new InvalidOperationException("Bộ dữ liệu CNTT bổ sung đang dở dang. Hãy tạo lại CSDL dev và chạy lại.");
        }

        await KhoiTaoDanhMucVaTaiKhoanAsync(ct);

        var dotCu = await SeedDotCuT03_2026Async(ct);
        var dotChinhId = await db.DotDATN.Where(x => x.MaDot == DemoCnttSeeder.MaDot).Select(x => x.Id).SingleAsync(ct);
        var dotKeId = await db.DotDATN.Where(x => x.MaDot == DemoCnttSeeder.MaDotLamLai).Select(x => x.Id).SingleAsync(ct);

        await BoSungDotChinhT10_2026Async(dotChinhId, dotCu.LamLaiHoSoId, ct);
        await SeedDotKeT03_2027Async(dotKeId, dotChinhId, ct);

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().TaoAsync(new QuyetDinhTaoRequest(
            _coSoId, DauHoanTat, clock.Today, LoaiQuyetDinh.Khac, "Trưởng phòng Đào tạo", null,
            "Quyết định tổng hợp hoàn tất khởi tạo dữ liệu đào tạo CNTT (A01–G06)."), ct));

        logger.LogInformation("Đã seed xong bộ dữ liệu CNTT bổ sung (A01–G06, T01–T18).");
    }

    // ------------------------------------------------------------------ 1. Danh mục mở rộng & tài khoản

    private async Task KhoiTaoDanhMucVaTaiKhoanAsync(CancellationToken ct)
    {
        _coSoId = ReferenceData.CoSoHcmId;
        _vaiTro = await db.VaiTro.ToDictionaryAsync(v => v.MaVaiTro, v => v.Id, ct);
        _hashChung = hasher.HashPassword(new TaiKhoan { TenDangNhap = "seed" }, Utc2CnttDataSeeder.MatKhauMacDinh);

        var khoaCntt = await db.Khoa.SingleAsync(k => k.CoSoId == _coSoId && k.MaKhoa == "CNTT", ct);
        _khoaCnttId = khoaCntt.Id;
        _bmCnttId = (await db.BoMon.SingleAsync(b => b.KhoaId == _khoaCnttId && b.MaBM == "CNTT", ct)).Id;
        _ctdtCnttId = (await db.ChuongTrinhDaoTao.SingleAsync(c => c.KhoaId == _khoaCnttId && c.MaCTDT == "7480201", ct)).Id;

        // CTĐT CNTT định hướng chuyên đề thay thế ĐATN (CoHocPhanThayThe = true) để demo A14 (T02) và A18
        // nhưng vẫn giữ nguyên duy nhất Khoa CNTT, Bộ môn CNTT (TBM Trần Thị Dung) và 14 giảng viên chuẩn UTC2 CNTT.
        var ctdtThayThe = await db.ChuongTrinhDaoTao.SingleOrDefaultAsync(c => c.KhoaId == _khoaCnttId && c.MaCTDT == "7480201-TT", ct);
        if (ctdtThayThe is null)
        {
            ctdtThayThe = new ChuongTrinhDaoTao
            {
                KhoaId = _khoaCnttId,
                MaCTDT = "7480201-TT",
                TenCTDT = "Cử nhân CNTT (Định hướng chuyên đề thay thế ĐATN)",
                Nganh = "Công nghệ thông tin",
                He = HeDaoTao.CuNhan,
                ChuongTrinh = LoaiChuongTrinh.DaiTra,
                TongTCYeuCau = 138,
                TCDATN = 10,
                TCTTTN = 3,
                CoHocPhanThayThe = true,
            };
            db.ChuongTrinhDaoTao.Add(ctdtThayThe);
            await db.SaveChangesAsync(ct);
        }
        _ctdtThayTheId = ctdtThayThe.Id;

        await DamBaoHocPhanThayTheCnttAsync(ct);

        _hocPhan = await db.HocPhan.ToDictionaryAsync(h => h.MaHP, StringComparer.OrdinalIgnoreCase, ct);
        _bangDiemMau = await db.BangDiem.Include(b => b.HocPhan).Where(b => b.SinhVien.MaSV == "6351071001").ToListAsync(ct);

        _pdt = await TaiKhoanAsync("pdt", ct);
        _tbmCntt = await TaiKhoanAsync("ttdung", ct);
        _ldkCntt = await TaiKhoanAsync("ldk.cntt", ct);
        _giaoVu = await TaiKhoanAsync("giaovu.cntt", ct);
        _thuVien = await TaiKhoanAsync("thuvien", ct);
    }

    private async Task DamBaoHocPhanThayTheCnttAsync(CancellationToken ct)
    {
        var specs = new (string Ma, string Ten, int TC)[]
        {
            ("U2-CD1", "Chuyên đề Công nghệ phần mềm nâng cao (thay thế ĐATN)", 5),
            ("U2-CD2", "Chuyên đề Hệ thống thông tin doanh nghiệp (thay thế ĐATN)", 5),
        };
        foreach (var (ma, ten, tc) in specs)
        {
            if (!await db.HocPhan.AnyAsync(h => h.MaHP == ma, ct))
            {
                db.HocPhan.Add(new HocPhan { MaHP = ma, TenHP = ten, SoTC = tc, LoaiHP = LoaiHocPhan.Thuong, TinhDiem = true });
            }
        }
        await db.SaveChangesAsync(ct);

        if (!await db.CTDTHocPhan.AnyAsync(x => x.CTDTId == _ctdtThayTheId, ct))
        {
            var goc = await db.CTDTHocPhan.AsNoTracking().Where(x => x.CTDTId == _ctdtCnttId).ToListAsync(ct);
            foreach (var g in goc)
            {
                db.CTDTHocPhan.Add(new CTDTHocPhan
                {
                    CTDTId = _ctdtThayTheId, HocPhanId = g.HocPhanId, HocKyKeHoach = g.HocKyKeHoach, LaHPThayTheDATN = false,
                });
            }
            var map = await db.HocPhan.ToDictionaryAsync(h => h.MaHP, ct);
            foreach (var (ma, _, _) in specs)
            {
                db.CTDTHocPhan.Add(new CTDTHocPhan
                {
                    CTDTId = _ctdtThayTheId, HocPhanId = map[ma].Id, HocKyKeHoach = 8, LaHPThayTheDATN = true,
                });
            }
            await db.SaveChangesAsync(ct);
        }
    }

    // ------------------------------------------------------------------ 2. Đợt cũ DATN-T03-2026 (Dong)

    private async Task<(long DotId, long LamLaiHoSoId)> SeedDotCuT03_2026Async(CancellationToken ct)
    {
        var svLamLai = await TaoSvMauAsync("6351079020", "Nguyễn Minh Khôi", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svHauKiem = await TaoSvMauAsync("6351079021", "Trần Bảo Ngọc", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 3.72m, ct: ct);

        // Bổ sung 25 sinh viên K63 thực tế từ đợt HK2 2025-2026 để phân bổ đều dữ liệu qua các đợt.
        var duAnCu = DemoCnttSeeder.PoolChoDotCu(DemoCnttSeeder.DocDuAn());
        var maCuList = duAnCu.Select(d => d.MaSV).ToList();
        var svThucTeMap = await db.SinhVien.AsNoTracking()
            .Where(s => maCuList.Contains(s.MaSV))
            .ToDictionaryAsync(s => s.MaSV, s => s.Id, ct);

        // Tạo tạm NgayNopQuyenHan > Today để nộp quyển qua service, sau đó trả về ngày lịch sử trước khi đóng đợt.
        var dotItem = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().TaoDotAsync(
            new DotDATNRequest(_coSoId, MaDotCu, "Đợt ĐATN tháng 03/2026 (HK2 2025–2026)", "2025-2026", 2,
                new DateOnly(2026, 3, 2), 13, clock.Today.AddDays(3)), ct));

        var hoSoRequests = new List<HoSoTrongDotRequest>
        {
            new(svLamLai, _ctdtCnttId),
            new(svHauKiem, _ctdtCnttId),
        };
        foreach (var d in duAnCu)
        {
            hoSoRequests.Add(new(svThucTeMap[d.MaSV], _ctdtCnttId));
        }
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().ThemHoSoAsync(
            dotItem.Id, hoSoRequests, ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotItem.Id, _pdt.TaiKhoanId, null, ct));

        var hoSo = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dotItem.Id)
            .Select(x => new { x.SinhVien.MaSV, x.Id, x.TrangThai }).ToDictionaryAsync(x => x.MaSV, x => x, ct);
        var hoSoId = hoSo.ToDictionary(k => k.Key, v => v.Value.Id);

        var tpnha = await TaiKhoanAsync("tpnha", ct);
        var tqhbang = await TaiKhoanAsync("tqhbang", ct);
        var ndhien = await TaiKhoanAsync("ndhien", ct);
        var tqkhanh = await TaiKhoanAsync("tqkhanh", ct);

        // Hai đề tài năm trước dùng làm dữ liệu đối chiếu trùng tên B10.
        var dt1 = await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotItem.Id, _bmCnttId, "Xây dựng hệ thống quản lý đồ án tốt nghiệp UTC2",
                "Đề tài đợt HK2 2025–2026 phục vụ đối chiếu trùng đề tài B10.", LoaiDeTai.HeThong), ct));
        var dt2 = await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotItem.Id, _bmCnttId, "Ứng dụng Deep Learning nhận diện biển báo giao thông",
                "Đề tài đợt HK2 2025–2026 của SV Trần Bảo Ngọc.", LoaiDeTai.HeThong), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dt1.Id, true, ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dt2.Id, true, ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
            new PhanCongRequest(hoSoId["6351079020"], tpnha.GiangVienId!.Value, tqhbang.GiangVienId, [], dt1.Id, true), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
            new PhanCongRequest(hoSoId["6351079021"], tpnha.GiangVienId!.Value, tqhbang.GiangVienId, [], dt2.Id, true), ct));

        string[] gvddDotCuPool = ["GV001", "GV002", "GV003", "GV004", "GV005", "GV008", "GV009", "GV011", "GV012", "GV013", "GV014"];
        var gvCache = new Dictionary<string, NguoiThucHien>();
        async Task<NguoiThucHien> GvByMa(string ma)
        {
            if (!gvCache.TryGetValue(ma, out var acc))
            {
                acc = await TaiKhoanGvTheoMaAsync(ma, ct);
                gvCache[ma] = acc;
            }
            return acc;
        }

        var giaoDotCu = new List<long> { hoSoId["6351079020"], hoSoId["6351079021"] };
        var gvDotCu = new List<(string MaSV, NguoiThucHien Gvhd, NguoiThucHien Gvdd)>();
        var idxCu = 0;
        foreach (var d in duAnCu)
        {
            if (hoSo[d.MaSV].TrangThai != TrangThaiSVTrongDot.DA_GIAO) continue;
            var gvhd = await GvByMa(d.MaGVHD);
            var maGvdd = gvddDotCuPool.Where(g => g != d.MaGVHD).ElementAt(idxCu % (gvddDotCuPool.Length - 1));
            var gvdd = await GvByMa(maGvdd);
            idxCu++;

            var dtCu = await _dong.ChayAsync(gvhd, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
                new DeTaiTaoRequest(dotItem.Id, _bmCnttId, d.TenDeTai, $"Đề tài ĐATN của sinh viên {d.HoTen} ({d.MaSV}), lớp {d.Lop}.", LoaiDeTai.CheTao), ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dtCu.Id, true, ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
                new PhanCongRequest(hoSoId[d.MaSV], gvhd.GiangVienId!.Value, gvdd.GiangVienId, [], dtCu.Id, true), ct));

            giaoDotCu.Add(hoSoId[d.MaSV]);
            gvDotCu.Add((d.MaSV, gvhd, gvdd));
        }

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().GhiNhanQuyetDinhAsync(
            dotItem.Id, new QuyetDinhGiaoRequest("QD005", new DateOnly(2026, 3, 1), null,
                giaoDotCu, "Trưởng phòng Đào tạo"), ct));

        foreach (var id in giaoDotCu)
        {
            await ChuyenT04Async(id, ct);
        }

        // 6351079020: trượt ở đợt cũ (PHAI_LAM_LAI) để làm gốc A21. 6351079021 + nhóm SV K63: hoàn tất và bảo vệ.
        var tkKhoi = await TaiKhoanAsync("6351079020", ct);
        var tkNgoc = await TaiKhoanAsync("6351079021", ct);
        await NopQuyenSachAsync(tkKhoi, hoSoId["6351079020"], "6351079020", ct);
        await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
            hoSoId["6351079020"], new YKienGvhdRequest(true, null, 6.0m, null), ct));
        await _dong.ChayAsync(tqhbang, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
            hoSoId["6351079020"], new DocDuyetRequest(KetQuaDocDuyetLoai.KhongDongY, "Chưa hoàn thiện phần thực nghiệm ở đợt 03/2026.", null, null), ct));

        await NopQuyenSachAsync(tkNgoc, hoSoId["6351079021"], "6351079021", ct);
        await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
            hoSoId["6351079021"], new YKienGvhdRequest(true, null, 9.0m, null), ct));
        await _dong.ChayAsync(tqhbang, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
            hoSoId["6351079021"], new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, "Đạt xuất sắc.", 9.0m, null), ct));

        foreach (var item in gvDotCu)
        {
            await NopQuyenSachAsync(await TaiKhoanAsync(item.MaSV, ct), hoSoId[item.MaSV], item.MaSV, ct);
            await _dong.ChayAsync(item.Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
                hoSoId[item.MaSV], new YKienGvhdRequest(true, null, 8.2m, null), ct));
            await _dong.ChayAsync(item.Gvdd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
                hoSoId[item.MaSV], new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, "Đạt yêu cầu bảo vệ.", 8.0m, null), ct));
        }

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IXetBaoVeBatchRunner>().ChayAsync(dotItem.Id, _pdt.TaiKhoanId, null, ct));

        var duocBaoVeCu = new List<string> { "6351079021" };
        foreach (var item in gvDotCu)
        {
            if (await db.SVTrongDot.AsNoTracking().Where(x => x.Id == hoSoId[item.MaSV]).Select(x => x.TrangThai).SingleAsync(ct) == TrangThaiSVTrongDot.DUOC_BAO_VE)
            {
                duocBaoVeCu.Add(item.MaSV);
            }
        }

        var phong1 = await db.PhongBaoVe.OrderBy(p => p.Id).Select(p => p.Id).FirstAsync(ct);
        var hdCu = await TaoVaChotNhieuNgayAsync(dotItem.Id, "HD001", "Hội đồng 1 – Bảo vệ ĐATN HK2 2025–2026", "QD006",
            new DateOnly(2026, 6, 15), phong1, clock.Today.AddDays(-12), duocBaoVeCu.Select(m => hoSoId[m]).ToList(), ndhien, tqhbang, tqkhanh,
            diemFunc: (_, _) => 8.5m, ct);

        var pbNgoc = await _dong.ChayAsync(tkNgoc, _coSoId, sp => sp.GetRequiredService<IQuyenService>().NopBanCuoiAsync(
            hoSoId["6351079021"], new MemoryStream(PdfMauSach("Bản cuối 6351079021")), "ban-cuoi-6351079021.pdf", "application/pdf", ct));
        await _dong.ThucHienAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IQuyenService>().BanCuoiGvhdXacNhanAsync(
            pbNgoc.Id, new BanCuoiXacNhanRequest(true, "Đạt yêu cầu bản cuối."), ct));
        await _dong.ChayAsync(_thuVien, _coSoId, sp => sp.GetRequiredService<IQuyenService>().ThuVienTiepNhanBanCuoiAsync(pbNgoc.Id, ct));

        foreach (var item in gvDotCu.Where(x => duocBaoVeCu.Contains(x.MaSV)))
        {
            var hs = await db.SVTrongDot.AsNoTracking().Where(x => x.Id == hoSoId[item.MaSV]).Select(x => x.TrangThai).SingleAsync(ct);
            if (hs != TrangThaiSVTrongDot.CHO_BAN_CUOI) continue;
            var pb = await _dong.ChayAsync(await TaiKhoanAsync(item.MaSV, ct), _coSoId, sp => sp.GetRequiredService<IQuyenService>().NopBanCuoiAsync(
                hoSoId[item.MaSV], new MemoryStream(PdfMauSach($"Bản cuối {item.MaSV}")), $"ban-cuoi-{item.MaSV}.pdf", "application/pdf", ct));
            await _dong.ThucHienAsync(item.Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().BanCuoiGvhdXacNhanAsync(
                pb.Id, new BanCuoiXacNhanRequest(true, "Đạt yêu cầu bản cuối."), ct));
            await _dong.ChayAsync(_thuVien, _coSoId, sp => sp.GetRequiredService<IQuyenService>().ThuVienTiepNhanBanCuoiAsync(pb.Id, ct));
        }

        // G06: mở hậu kiểm sau tốt nghiệp trên hồ sơ HOAN_TAT.
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().MoHauKiemAsync(
            hoSoId["6351079021"], new LiemChinhMoHauKiemRequest("G06: Mở hậu kiểm đối chiếu mã nguồn và tài liệu tham khảo sau tốt nghiệp."), ct));

        // Trả lại ngày lịch sử rồi đóng đợt cũ.
        var dotEntity = await db.DotDATN.SingleAsync(x => x.Id == dotItem.Id, ct);
        dotEntity.NgayNopQuyenHan = new DateOnly(2026, 6, 5);
        foreach (var l in await db.LichBaoVe.Where(x => x.HoiDongId == hdCu).ToListAsync(ct))
        {
            l.NgayBaoVe = new DateOnly(2026, 6, 20);
        }
        await db.SaveChangesAsync(ct);
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().DongDotAsync(dotItem.Id, ct));

        return (dotItem.Id, hoSoId["6351079020"]);
    }

    // ------------------------------------------------------------------ 3. Bổ sung đợt chính DATN-T10-2026

    private async Task BoSungDotChinhT10_2026Async(long dotId, long hoSoKhoiDotCuId, CancellationToken ct)
    {
        var tqhbang = await TaiKhoanAsync("tqhbang", ct);
        var ndhien = await TaiKhoanAsync("ndhien", ct);
        var tpnha = await TaiKhoanAsync("tpnha", ct);
        var ptmien = await TaiKhoanAsync("ptmien", ct);
        var nvthai = await TaiKhoanAsync("nvthai", ct);
        var ntduong = await TaiKhoanAsync("ntduong", ct);
        var tqkhanh = await TaiKhoanAsync("tqkhanh", ct);
        var ttmanh = await TaiKhoanAsync("ttmanh", ct);
        var tdanh = await TaiKhoanAsync("tdanh", ct);
        var lnhieu = await TaiKhoanAsync("lnhieu", ct);
        var pthy = await TaiKhoanAsync("pthy", ct);
        var lntung = await TaiKhoanAsync("lntung", ct);

        await BoSungDuLieuNenDotChinhAsync(dotId, tqhbang, ct);

        // --- A. Xét giao ĐATN (A01–A21, T01–T07) ---
        await SeedNhomXetGiaoAsync(dotId, hoSoKhoiDotCuId, ct);

        // --- B/C/D. Đề tài nhóm, đồng HD, đổi GVHD, chậm tiến độ, tạm dừng, rút, sửa gấp, GVĐD trễ, K5 biên ---
        await SeedNhomThucHienVaDocDuyetAsync(dotId, tpnha, ptmien, nvthai, ntduong, tqhbang, tqkhanh, lntung, ct);

        // --- E/F/G. Hội đồng B (bổ sung E06/E07/E09), Hội đồng C (trực tuyến E08 + E04 + E12), Hội đồng D (Nháp), Hội đồng E (Chốt toàn diện) ---
        await SeedCacHoiDongVaSauBaoVeAsync(dotId, ndhien, tqhbang, tqkhanh, lnhieu, ttmanh, tdanh, pthy, tpnha, ptmien, ct);

        // --- Quản lý Quyết định (Điều chỉnh + Nháp gắn đối tượng) ---
        await SeedQuyetDinhBoSungAsync(dotId, ct);
    }

    private async Task BoSungDuLieuNenDotChinhAsync(long dotId, NguoiThucHien tqhbang, CancellationToken ct)
    {
        // Ca bảo vệ (A3) và phòng bổ sung.
        if (!await db.CaBaoVe.AnyAsync(x => x.DotId == dotId, ct))
        {
            await _dong.ChayAsync(_giaoVu, _coSoId, sp => sp.GetRequiredService<ICaBaoVeService>().LuuAsync(dotId, new LuuCaBaoVeRequest([
                new CaBaoVeItem(1, new TimeOnly(7, 30), new TimeOnly(9, 30)),
                new CaBaoVeItem(2, new TimeOnly(9, 45), new TimeOnly(11, 45)),
                new CaBaoVeItem(3, new TimeOnly(13, 30), new TimeOnly(15, 30)),
                new CaBaoVeItem(4, new TimeOnly(15, 45), new TimeOnly(17, 45)),
            ]), ct));
        }

        if (!await db.PhongBaoVe.AnyAsync(x => x.CoSoId == _coSoId && x.TenPhong.Contains("303"), ct))
        {
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IPhongBaoVeService>()
                .TaoAsync(new PhongBaoVeRequest(_coSoId, "Phòng 303 – UTC2 (Trực tuyến)", 40), ct));
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IPhongBaoVeService>()
                .TaoAsync(new PhongBaoVeRequest(_coSoId, "Hội trường C – UTC2", 120), ct));
        }

        // Lập biên bản cho các buổi của HD001 đã chốt (trước đó chưa có BienBan).
        var lichHdA = await db.LichBaoVe.AsNoTracking()
            .Where(x => x.HoiDong.DotId == dotId && x.HoiDong.MaHD == "HD001" && !db.BienBan.Any(b => b.LichBaoVeId == x.Id))
            .Select(x => new { x.Id, x.SVTrongDot.SinhVien.MaSV })
            .ToListAsync(ct);
        foreach (var l in lichHdA)
        {
            await _dong.ChayAsync(tqhbang, _coSoId, sp => sp.GetRequiredService<IBienBanService>().LapAsync(l.Id,
                new LapBienBanRequest($"Biên bản buổi bảo vệ ĐATN của sinh viên {l.MaSV} tại Hội đồng HD001: sinh viên trình bày đầy đủ sản phẩm, trả lời câu hỏi của Hội đồng."), ct));
        }

        // Kết luận 1 hồ sơ liêm chính sẵn có của HD-CNTT-A để có cả DangXuLy lẫn DaKetLuan (CoViPham = false).
        var lc6351071034 = await db.HoSoLiemChinh.AsNoTracking()
            .Where(x => x.SVTrongDot.DotId == dotId && x.SVTrongDot.SinhVien.MaSV == "6351071034" && x.TrangThai == TrangThaiLiemChinh.DangXuLy)
            .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
        if (lc6351071034 is { } lcId)
        {
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().GhiNhanAsync(lcId,
                new LiemChinhGhiNhanRequest("Đã kiểm tra phần trùng lặp: chủ yếu là trích dẫn khung pháp lý và đoạn mã mẫu thư viện chuẩn."), ct));
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().KetLuanAsync(lcId,
                new LiemChinhKetLuanRequest(false, "Không vi phạm liêm chính học thuật; chấp nhận phần giải trình của sinh viên."), ct));
        }

        // Đẩy xét tốt nghiệp lượt đầu cho 6351071058 (HOAN_TAT) nếu chưa đẩy.
        var hs1058 = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && x.SinhVien.MaSV == "6351071058" && x.TrangThai == TrangThaiSVTrongDot.HOAN_TAT)
            .Select(x => (long?)x.Id).FirstOrDefaultAsync(ct);
        if (hs1058 is { } id1058 && !await db.LuotDayXetSV.AnyAsync(x => x.SVTrongDotId == id1058, ct))
        {
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IXetTotNghiepService>().DayXetAsync(
                dotId, new DayXetRequest([id1058], false), ct));
        }
    }

    private async Task SeedNhomXetGiaoAsync(long dotId, long hoSoKhoiDotCuId, CancellationToken ct)
    {
        // T01 / A03 / A04: Nợ 6 TC (U2-TRR 3 + U2-XSTK 3) + Đang học 4 TC (U2-TAB1 Tiếng Anh B1) = đúng 10 TC -> ĐƯỢC GIAO (A03).
        var sv01 = await TaoSvMauAsync("6351079001", "Lê Hoàng Phúc", 63, _ctdtCnttId, kyCuoi: "2026.2",
            rot: ["U2-TRR", "U2-XSTK"], dangHoc: ["U2-TAB1"], ct: ct);

        // T02 / A02 / A13 / A20: Nợ 6 TC + Đang học 2 TC (U2-HDHWS) = 8 TC -> CHO_XET + khiếu nại xét giao chờ PĐT xử lý.
        var sv02 = await TaoSvMauAsync("6351079002", "Nguyễn Thị Mai", 63, _ctdtCnttId, kyCuoi: "2026.2",
            rot: ["U2-TRR", "U2-XSTK"], dangHoc: ["U2-HDHWS"], ct: ct);

        // T06 / A05: Nợ GDQP (8 TC) + GDTC (3 TC) = 11 TC loại trừ -> ĐƯỢC GIAO (BiLoaiTru = true, A05).
        var sv03 = await TaoSvMauAsync("6351079003", "Phạm Quốc Anh", 63, _ctdtCnttId, kyCuoi: "2026.2",
            rot: ["GDQP", "U2-GDTCF1", "U2-GDTCF2", "U2-GDTCF3"], ct: ct);

        // T03 / A06: Đúng tiến độ, nợ 8 TC (U2-CSDL 3 + U2-MMT 3 + U2-GT1 2) + chưa học TTTN -> ĐƯỢC GIAO kèm cả 2 cờ.
        var sv04 = await TaoSvMauAsync("6351079004", "Võ Thành Trung", 63, _ctdtCnttId, kyCuoi: "2026.2",
            rot: ["U2-CSDL", "U2-MMT", "U2-GT1"], boQua: ["U2-TTTNCN"], ct: ct);

        // T04 / A07: Trễ tiến độ (2025.2), nợ 8 TC + chưa học TTTN (3 TC) = 11 TC -> KHONG_DU_DK (A07).
        var sv05 = await TaoSvMauAsync("6351079005", "Trần Thị Kim Ngân", 63, _ctdtCnttId, kyCuoi: "2025.2",
            rot: ["U2-CSDL", "U2-MMT", "U2-GT1"], boQua: ["U2-TTTNCN"], ct: ct);

        // T05 / A07 pass: Trễ tiến độ (2025.2), nợ 8 TC nhưng ĐÃ ĐẠT TTTN -> ĐƯỢC GIAO.
        var sv06 = await TaoSvMauAsync("6351079006", "Đỗ Gia Huy", 63, _ctdtCnttId, kyCuoi: "2025.2",
            rot: ["U2-CSDL", "U2-MMT", "U2-GT1"], ct: ct);

        // T07 / A08 & A09: Điểm X (U2-HDHWS 2 TC) + Nợ 6 TC (U2-TRR, U2-XSTK) = 8 TC; điểm R (U2-TAB1 4 TC miễn học) không tính vào nợ.
        var sv07 = await TaoSvMauAsync("6351079007", "Huỳnh Ngọc Bảo", 63, _ctdtCnttId, kyCuoi: "2026.2",
            rot: ["U2-TRR", "U2-XSTK"], diemX: ["U2-HDHWS"], diemR: ["U2-TAB1"], ct: ct);

        // A10 / G1: Bảng điểm sạch nhưng đang bị kỷ luật đình chỉ học tập -> KHONG_DU_DK (A10).
        var sv08 = await TaoSvMauAsync("6351079008", "Bùi Minh Tuấn", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        db.KyLuatSV.Add(new KyLuatSV
        {
            SinhVienId = sv08,
            MucKyLuat = "DinhChiCoThoiHan",
            TuNgay = clock.Today.AddDays(-30),
            DenNgay = clock.Today.AddDays(60),
            DinhChiHocTap = true,
            TruyCuuHinhSu = false,
            NguonCTSV = "CTSV_UTC2",
        });
        await db.SaveChangesAsync(ct);

        // A14 / T02: CTĐT 7480201-TT (CoHocPhanThayThe = true) nợ 12 TC -> KHONG_DU_DK_CHUYEN_THAY_THE.
        var sv09 = await TaoSvMauAsync("6351079009", "Ngô Thanh Hà", 63, _ctdtThayTheId, kyCuoi: "2026.2",
            rot: ["U2-CSDL", "U2-MMT", "U2-TRR", "U2-XSTK"], ct: ct);

        // A11: SV nghỉ học tạm thời đầu đợt (KHÔNG thêm vào đợt để demo lỗi chặn UPM_A11_NGHI_TAM_THOI).
        await TaoSvMauAsync("6351079010", "Đinh Hoàng Nam", 63, _ctdtCnttId, kyCuoi: "2026.2",
            trangThaiHocTap: TrangThaiHocTap.NghiTamThoi, ct: ct);

        // A15 / A16 / T17 (O2 đã chốt): K66 và K67 cùng đợt -> cùng áp UTC-2021.
        var sv11 = await TaoSvMauAsync("6651079001", "Phan Minh Châu", 66, _ctdtCnttId, kyCuoi: "2028.2", ct: ct);
        var sv12 = await TaoSvMauAsync("6751079001", "Lý Gia Khang", 67, _ctdtCnttId, kyCuoi: "2029.2", ct: ct);

        // A18: 1 SV học 2 CTĐT song song (7480201 + 7480201-TT thuộc Khoa CNTT).
        var sv13 = await TaoSvMauAsync("6351079013", "Vũ Hải Đăng", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);

        // A19 & A20: ban đầu nợ 12 TC -> KHONG_DU_DK -> khiếu nại + cập nhật điểm (còn 9 TC) -> XetLaiAsync -> DU_DK (2 snapshot).
        var sv14 = await TaoSvMauAsync("6351079014", "Tô Nhật Linh", 63, _ctdtCnttId, kyCuoi: "2026.2",
            rot: ["U2-TRR", "U2-XSTK", "U2-CSDL", "U2-MMT"], ct: ct);

        // A21: 6351079020 làm lại lần 1 từ đợt cũ DATN-T03-2026.
        var svKhoiId = await db.SinhVien.Where(s => s.MaSV == "6351079020").Select(s => s.Id).SingleAsync(ct);

        var hoSoRequests = new List<HoSoTrongDotRequest>
        {
            new(sv01, _ctdtCnttId),
            new(sv02, _ctdtCnttId),
            new(sv03, _ctdtCnttId),
            new(sv04, _ctdtCnttId),
            new(sv05, _ctdtCnttId),
            new(sv06, _ctdtCnttId),
            new(sv07, _ctdtCnttId),
            new(sv08, _ctdtCnttId),
            new(sv09, _ctdtThayTheId),
            new(sv11, _ctdtCnttId),
            new(sv12, _ctdtCnttId),
            new(sv13, _ctdtCnttId),
            new(sv13, _ctdtThayTheId), // Hồ sơ thứ 2 (A18)
            new(sv14, _ctdtCnttId),
            new(svKhoiId, _ctdtCnttId, hoSoKhoiDotCuId),
        };
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().ThemHoSoAsync(dotId, hoSoRequests, ct));

        // Xét từng hồ sơ vừa thêm qua XetLaiAsync (không chạm vào các SV CHO_XET có sẵn như 6351071018).
        var danhSachMoi = await db.SVTrongDot.AsNoTracking()
            .Where(x => x.DotId == dotId && !db.XetDieuKien.Any(k => k.SVTrongDotId == x.Id)
                && (x.SinhVien.MaSV.StartsWith("6351079") || x.SinhVien.MaSV.StartsWith("6651079") || x.SinhVien.MaSV.StartsWith("6751079")))
            .Select(x => new { x.Id, x.SinhVien.MaSV })
            .ToListAsync(ct);
        foreach (var hs in danhSachMoi)
        {
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().XetLaiAsync(hs.Id, ct));
        }

        // A20: 6351079002 gửi khiếu nại xét giao đang ChoXuLy.
        var hs02Id = danhSachMoi.Single(x => x.MaSV == "6351079002").Id;
        var tk02 = await TaiKhoanAsync("6351079002", ct);
        await _dong.ChayAsync(tk02, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().TaoKhieuNaiAsync(
            hs02Id, new DonKhieuNaiRequest("Em đã nộp đơn xin xét miễn điểm học phần U2-HDHWS (2 TC), kính đề nghị Phòng ĐT xem xét lại kết quả xét giao."), ct));

        // A19 + A20: 6351079014 gửi khiếu nại -> cập nhật điểm 1 môn thành Đạt -> PĐT chấp nhận khiếu nại + XetLaiAsync.
        var hs14Id = danhSachMoi.Single(x => x.MaSV == "6351079014").Id;
        var tk14 = await TaiKhoanAsync("6351079014", ct);
        var kn14Id = await _dong.ChayAsync(tk14, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().TaoKhieuNaiAsync(
            hs14Id, new DonKhieuNaiRequest("Điểm thi lại môn Cơ sở dữ liệu (U2-CSDL) vừa được phòng Đào tạo cập nhật đạt 7,0."), ct));
        var bdCsdl = await db.BangDiem.SingleAsync(b => b.SinhVienId == sv14 && b.HocPhan.MaHP == "U2-CSDL", ct);
        bdCsdl.Diem10 = 7.0m;
        bdCsdl.DiemChu = "B";
        bdCsdl.Diem4 = 3.0m;
        bdCsdl.TrangThaiDiem = TrangThaiDiem.Dat;
        await db.SaveChangesAsync(ct);
        await _dong.ThucHienAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().XuLyKhieuNaiAsync(
            kn14Id, new XuLyKhieuNaiRequest(true, "Đã xác nhận cập nhật điểm U2-CSDL trên QLĐT, cho xét lại."), ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().XetLaiAsync(hs14Id, ct));

        // 6351079020 (làm lại lần 1): giao đề tài và đọc duyệt Không đồng ý -> PHAI_LAM_LAI để làm lại lần 2 sang DATN-T03-2027.
        var hsKhoiId = danhSachMoi.Single(x => x.MaSV == "6351079020").Id;
        var tpnha = await TaiKhoanAsync("tpnha", ct);
        var tqhbang = await TaiKhoanAsync("tqhbang", ct);
        var dtKhoi = await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotId, _bmCnttId, "Phát triển hệ thống theo dõi xe buýt thông minh (Lần làm lại 1)",
                "Đề tài làm lại lần 1 của sinh viên Nguyễn Minh Khôi.", LoaiDeTai.HeThong), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dtKhoi.Id, true, ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
            new PhanCongRequest(hsKhoiId, tpnha.GiangVienId!.Value, tqhbang.GiangVienId, [], dtKhoi.Id, true), ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().GhiNhanQuyetDinhAsync(
            dotId, new QuyetDinhGiaoRequest("QD007", new DateOnly(2026, 10, 10), null, [hsKhoiId], "Trưởng phòng Đào tạo"), ct));
        await ChuyenT04Async(hsKhoiId, ct);
        var tkKhoi = await TaiKhoanAsync("6351079020", ct);
        await NopQuyenSachAsync(tkKhoi, hsKhoiId, "6351079020", ct);
        await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
            hsKhoiId, new YKienGvhdRequest(false, "D05: Sinh viên không hoàn thành đủ nội dung yêu cầu ở lần thực hiện này.", null, null), ct));
    }

    private async Task SeedNhomThucHienVaDocDuyetAsync(long dotId, NguoiThucHien tpnha, NguoiThucHien ptmien, NguoiThucHien nvthai,
        NguoiThucHien ntduong, NguoiThucHien tqhbang, NguoiThucHien tqkhanh, NguoiThucHien lntung, CancellationToken ct)
    {
        // Chuẩn bị danh sách SV bổ sung cho nhóm B/C/D.
        var svNhom3 = await TaoSvMauAsync("6351079015", "Nguyễn Hoàng Anh", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 1.85m, ct: ct); // T18: hoãn K5 trong nhóm 3 SV
        var svNhom2 = await TaoSvMauAsync("6351079033", "Nguyễn Hoàng Phúc", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 3.15m, ct: ct);
        var svDongHd = await TaoSvMauAsync("6351079034", "Phan Tuấn Khanh", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svCham = await TaoSvMauAsync("6351079035", "Trần Văn Dũng", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svRut = await TaoSvMauAsync("6351079036", "Lê Đức Minh", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svGiaHan = await TaoSvMauAsync("6351079037", "Nguyễn Gia Hân", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svTamDungDone = await TaoSvMauAsync("6351079016", "Lê Thảo Vy", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svTamDungCho = await TaoSvMauAsync("6351079017", "Trương Quang Minh", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svGvhdTuChoi = await TaoSvMauAsync("6351079038", "Vũ Thị Thu Hiền", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svSuaGapPass = await TaoSvMauAsync("6351079039", "Đặng Quốc Bảo", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svSuaGapChoV2 = await TaoSvMauAsync("6351079031", "Hoàng Văn Kiên", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svBienGpaPass = await TaoSvMauAsync("6351079018", "Đoàn Minh Nhật", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 1.895m, ct: ct); // T08 -> 1.90
        var svBienGpaFail = await TaoSvMauAsync("6351079019", "Cao Thị Thu Thảo", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 1.8949m, ct: ct); // T09 -> 1.89
        var svXungDot = await TaoSvMauAsync("6351079032", "Phạm Bảo Trâm", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);

        var sv1019 = await db.SinhVien.Where(s => s.MaSV == "6351071019").Select(s => s.Id).SingleAsync(ct);
        await BaoDamHocPhanDatAsync(sv1019, "U2-TAB1", ct);
        await db.SaveChangesAsync(ct);
        var sv1024 = await db.SinhVien.Where(s => s.MaSV == "6351071024").Select(s => s.Id).SingleAsync(ct);
        var sv1028 = await db.SinhVien.Where(s => s.MaSV == "6351071028").Select(s => s.Id).SingleAsync(ct);
        var sv1051 = await db.SinhVien.Where(s => s.MaSV == "6351071051").Select(s => s.Id).SingleAsync(ct);

        long[] svIds = [sv1019, svNhom2, svNhom3, sv1024, sv1028, sv1051, svDongHd, svCham, svRut, svGiaHan,
            svTamDungDone, svTamDungCho, svGvhdTuChoi, svSuaGapPass, svSuaGapChoV2, svBienGpaPass, svBienGpaFail, svXungDot];
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().ThemHoSoAsync(
            dotId, svIds.Select(id => new HoSoTrongDotRequest(id, _ctdtCnttId)).ToList(), ct));

        var hoSo = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dotId && svIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVien.MaSV, x.Id }).ToDictionaryAsync(x => x.MaSV, x => x.Id, ct);
        foreach (var id in hoSo.Values)
        {
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().XetLaiAsync(id, ct));
        }

        // B07: GV ptmien khai báo xung đột lợi ích với 6351079032 (SV vẫn ở CHO_XET đủ ĐK để thử phân công bị chặn).
        await _dong.ChayAsync(ptmien, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().KhaiBaoXungDotAsync(
            new KhaiBaoXungDotRequest(svXungDot, "B07: Có quan hệ họ hàng với sinh viên Phạm Bảo Trâm."), ct));

        // B02 + T18: Đề tài nhóm 3 SV (MaxSV = 3, LoaiDeTai = HeThong).
        var dtNhom = await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotId, _bmCnttId, "Xây dựng nền tảng Microservices quản lý vận tải thông minh UTC2",
                "Đề tài nhóm 3 sinh viên (B02/D15/T18): phân hệ điều hành, bản đồ số và API Gateway.", LoaiDeTai.HeThong, MaxSV: 3), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dtNhom.Id, true, ct));
        foreach (var ma in new[] { "6351071019", "6351079033", "6351079015" })
        {
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
                new PhanCongRequest(hoSo[ma], tpnha.GiangVienId!.Value, ptmien.GiangVienId, [], dtNhom.Id, VuotQuotaXacNhan: true), ct));
        }

        // Các SV còn lại (trừ 6351079032 ở CHO_XET) mỗi SV một đề tài + phân công.
        // Phân bổ đều GVHD/GVĐD qua toàn bộ giảng viên CNTT để tránh dồn tải (chừa nvthai < 8 để B08 chuyển GVHD).
        var gv013 = await TaiKhoanGvTheoMaAsync("GV013", ct);
        var ttmanh = await TaiKhoanAsync("ttmanh", ct);
        var tdanh = await TaiKhoanAsync("tdanh", ct);
        var lnhieu = await TaiKhoanAsync("lnhieu", ct);
        var pthy = await TaiKhoanAsync("pthy", ct);
        var ndhien = await TaiKhoanAsync("ndhien", ct);
        var giaoIds = new List<long> { hoSo["6351071019"], hoSo["6351079033"], hoSo["6351079015"] };
        var cauHinhRieng = new (string MaSV, NguoiThucHien Gvhd, NguoiThucHien? Gvdd, long[] DongHd, string TenDeTai)[]
        {
            ("6351071024", tpnha, null, [], "Phân tích và tối ưu hiệu năng truy vấn trên cơ sở dữ liệu phân tán"),
            ("6351071028", ntduong, null, [], "Ứng dụng AI hỗ trợ chấm bài lập trình tự động"),
            ("6351071051", ttmanh, tqkhanh, [], "Xây dựng hệ thống giám sát hành vi tài xế thời gian thực"),
            ("6351079034", tpnha, tqhbang, [lntung.GiangVienId!.Value], "Thiết kế kiến trúc Cloud-Native trên Kubernetes cho doanh nghiệp logistics"),
            ("6351079035", gv013, tdanh, [], "Xây dựng ứng dụng di động quản lý chi tiêu cá nhân tích hợp OCR"),
            ("6351079036", tdanh, pthy, [], "Phân tích dữ liệu cảm biến IoT giao thông đô thị"),
            ("6351079037", ntduong, lntung, [], "Hệ thống gợi ý lộ trình vận tải tối ưu đa điểm dừng"),
            ("6351079016", lntung, lnhieu, [], "Nền tảng học trực tuyến tương tác thời gian thực bằng WebRTC"),
            ("6351079017", tqkhanh, gv013, [], "Xây dựng hệ thống phát hiện bất thường trong log máy chủ"),
            ("6351079038", pthy, ttmanh, [], "Ứng dụng Computer Vision đếm lưu lượng phương tiện giao thông"),
            ("6351079039", tqkhanh, tqhbang, [], "Hệ thống quản lý kho hàng thông minh sử dụng RFID và Mobile App"),
            ("6351079031", ptmien, ndhien, [], "Xây dựng công cụ kiểm thử tự động API theo đặc tả OpenAPI"),
            ("6351079018", lnhieu, ndhien, [], "Xây dựng hệ thống chatbot tư vấn tuyển sinh sử dụng RAG"),
            ("6351079019", tdanh, ttmanh, [], "Phân tích cảm xúc bình luận tiếng Việt trên mạng xã hội"),
        };

        var gvTheoMa = cauHinhRieng.ToDictionary(c => c.MaSV, c => (c.Gvhd, c.Gvdd));
        foreach (var c in cauHinhRieng)
        {
            var dt = await _dong.ChayAsync(c.Gvhd, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
                new DeTaiTaoRequest(dotId, _bmCnttId, c.TenDeTai, $"Đề tài chuyên ngành CNTT của SV {c.MaSV}.", LoaiDeTai.CheTao), ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dt.Id, true, ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
                new PhanCongRequest(hoSo[c.MaSV], c.Gvhd.GiangVienId!.Value, c.Gvdd?.GiangVienId, c.DongHd, dt.Id, VuotQuotaXacNhan: true), ct));
            giaoIds.Add(hoSo[c.MaSV]);
        }

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().GhiNhanQuyetDinhAsync(
            dotId, new QuyetDinhGiaoRequest("QD008", new DateOnly(2026, 10, 11), null, giaoIds, "Trưởng phòng Đào tạo"), ct));

        foreach (var id in giaoIds)
        {
            await ChuyenT04Async(id, ct);
        }

        var mocs = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<ITienDoService>().DanhSachMocAsync(dotId, ct));
        var m1Id = mocs.Single(m => m.MaMoc == MaMocTienDo.M1).Id;
        var m2Id = mocs.Single(m => m.MaMoc == MaMocTienDo.M2).Id;
        var m3Id = mocs.Single(m => m.MaMoc == MaMocTienDo.M3).Id;

        // Phiếu giao nhiệm vụ riêng cho nhóm 3 SV (B02) và một số SV tiêu biểu.
        foreach (var (ma, gvhd) in new[] { ("6351071019", tpnha), ("6351079033", tpnha), ("6351079015", tpnha), ("6351071024", tpnha), ("6351079034", tpnha) })
        {
            await _dong.ChayAsync(gvhd, _coSoId, sp => sp.GetRequiredService<ITienDoService>().LuuPhieuAsync(hoSo[ma],
                new PhieuGiaoNhiemVuRequest($"Nhiệm vụ ĐATN riêng cho sinh viên {ma}: thiết kế kiến trúc, cài đặt và kiểm thử phân hệ được giao.",
                    "Quyển thuyết minh PDF + mã nguồn trên Git + slide báo cáo.", new DateOnly(2026, 10, 15)), ct));
        }

        // B11: Đồng hướng dẫn (GV thỉnh giảng BM CNTT lntung) nhận xét báo cáo tiến độ M1 của 6351079034.
        var bcDongHd = await _dong.ChayAsync(await TaiKhoanAsync("6351079034", ct), _coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
            hoSo["6351079034"], m1Id, new MemoryStream(PdfMauSach("BC M1 6351079034")), "bao-cao-m1.pdf", "application/pdf",
            new NopBaoCaoRequest(35m, true), ct));
        await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NhanXetBaoCaoAsync(
            bcDongHd.Id, new NhanXetBaoCaoRequest(8.5m, "Đề cương rõ ràng, phù hợp thực tế doanh nghiệp."), ct));
        await _dong.ChayAsync(lntung, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NhanXetBaoCaoAsync(
            bcDongHd.Id, new NhanXetBaoCaoRequest(null, "Đồng hướng dẫn (ThS. Lê Nhật Tùng): kiến trúc Kubernetes bám sát chuẩn triển khai sản xuất."), ct));

        // B08: 6351071024 nộp M1 -> gửi đơn đổi GVHD -> TBM duyệt kèm QĐ điều chỉnh QD009 (chuyển sang ThS. Nguyễn Vũ Thái).
        var tk1024 = await TaiKhoanAsync("6351071024", ct);
        var bc1024 = await _dong.ChayAsync(tk1024, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
            hoSo["6351071024"], m1Id, new MemoryStream(PdfMauSach("BC M1 6351071024")), "bao-cao-m1.pdf", "application/pdf",
            new NopBaoCaoRequest(35m, true), ct));
        await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NhanXetBaoCaoAsync(
            bc1024.Id, new NhanXetBaoCaoRequest(8.0m, "Đã duyệt đề cương M1 trước khi bàn giao GVHD."), ct));
        var donDoiGv = await _dong.ChayAsync(tk1024, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().TaoDonDieuChinhAsync(
            hoSo["6351071024"], new DonDieuChinhTaoRequest(LoaiDon.DoiGVHD, "Thầy Trần Phong Nhã đi công tác dài hạn, xin đổi sang ThS. Nguyễn Vũ Thái hướng dẫn tiếp."), ct));
        await _dong.ThucHienAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().DuyetDonDieuChinhAsync(
            donDoiGv, new DuyetDonDieuChinhRequest(true, "B08: Chấp thuận đổi GVHD theo phân công Bộ môn.", "QD009",
                new DateOnly(2026, 11, 15), nvthai.GiangVienId, null, null), ct));

        // B08 đang chờ xử lý: 6351071028 gửi đơn DoiGVHD ChoXuLy.
        await _dong.ChayAsync(await TaiKhoanAsync("6351071028", ct), _coSoId, sp => sp.GetRequiredService<IDeTaiService>().TaoDonDieuChinhAsync(
            hoSo["6351071028"], new DonDieuChinhTaoRequest(LoaiDon.DoiGVHD, "Xin chuyển sang giảng viên chuyên sâu về AI/NLP để phù hợp hướng đề tài."), ct));

        // C01 / C02: 6351079035 chậm tiến độ (M1 20% CanhBao, M2 40% CanhBao < 60%).
        var tkCham = await TaiKhoanAsync("6351079035", ct);
        await _dong.ChayAsync(tkCham, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
            hoSo["6351079035"], m1Id, new MemoryStream(PdfMauSach("BC M1 cham")), "bc-m1.pdf", "application/pdf", new NopBaoCaoRequest(20m, true), ct));
        await _dong.ChayAsync(tkCham, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
            hoSo["6351079035"], m2Id, new MemoryStream(PdfMauSach("BC M2 cham")), "bc-m2.pdf", "application/pdf", new NopBaoCaoRequest(40m, true), ct));

        // C04: 6351079036 xin dừng -> TBM duyệt qua DonTuTongQuatService -> RUT (T06).
        var donXinDung = await _dong.ChayAsync(await TaiKhoanAsync("6351079036", ct), _coSoId, sp => sp.GetRequiredService<ITienDoService>().TaoDonAsync(
            hoSo["6351079036"], new DonTienDoTaoRequest(LoaiDon.XinDung, "Xin dừng thực hiện ĐATN học kỳ này vì lý do gia đình đột xuất."), ct));
        await _dong.ThucHienAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDonTuTongQuatService>().XuLyAsync(
            donXinDung.DonTuId, new DonTuXuLyRequest(true, "Bộ môn đồng ý cho sinh viên dừng ĐATN (C04/T06)."), ct));

        // C05: 6351079037 nộp M1, M2 rồi gửi đơn GiaHan -> GVHD duyệt gia hạn M3 đến 2027-01-27.
        var tkGiaHan = await TaiKhoanAsync("6351079037", ct);
        await _dong.ChayAsync(tkGiaHan, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
            hoSo["6351079037"], m1Id, new MemoryStream(PdfMauSach("BC M1 gia han")), "bc-m1.pdf", "application/pdf", new NopBaoCaoRequest(35m, true), ct));
        await _dong.ChayAsync(tkGiaHan, _coSoId, sp => sp.GetRequiredService<ITienDoService>().NopBaoCaoAsync(
            hoSo["6351079037"], m2Id, new MemoryStream(PdfMauSach("BC M2 gia han")), "bc-m2.pdf", "application/pdf", new NopBaoCaoRequest(65m, true), ct));
        var donGiaHan = await _dong.ChayAsync(tkGiaHan, _coSoId, sp => sp.GetRequiredService<ITienDoService>().TaoDonAsync(
            hoSo["6351079037"], new DonTienDoTaoRequest(LoaiDon.GiaHan, "Xin gia hạn mốc M3 thêm 2 tuần do mở rộng tập dữ liệu thử nghiệm."), ct));
        await _dong.ThucHienAsync(gvTheoMa["6351079037"].Gvhd, _coSoId, sp => sp.GetRequiredService<IDonTuTongQuatService>().XuLyAsync(
            donGiaHan.DonTuId, new DonTuXuLyRequest(true, "GVHD đồng ý gia hạn.", HanMoi: new DateOnly(2027, 1, 27)), ct));

        // C03: 6351079016 nghỉ tạm thời -> PĐT duyệt đơn TamDung -> TAM_DUNG (T05). 6351079017 giữ đơn TamDung ChoXuLy.
        var sv16 = await db.SinhVien.SingleAsync(s => s.Id == svTamDungDone, ct);
        sv16.TrangThaiHocTap = TrangThaiHocTap.NghiTamThoi;
        var sv17 = await db.SinhVien.SingleAsync(s => s.Id == svTamDungCho, ct);
        sv17.TrangThaiHocTap = TrangThaiHocTap.NghiTamThoi;
        await db.SaveChangesAsync(ct);

        var donTamDungDone = await _dong.ChayAsync(await TaiKhoanAsync("6351079016", ct), _coSoId, sp => sp.GetRequiredService<IDonTuTongQuatService>().TaoAsync(
            hoSo["6351079016"], new DonTuTaoRequest(LoaiDon.TamDung, "C03: Xin tạm dừng bảo lưu kết quả ĐATN do có quyết định nghỉ học tạm thời."), ct));
        await _dong.ThucHienAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDonTuTongQuatService>().XuLyAsync(
            donTamDungDone.Id, new DonTuXuLyRequest(true, "Đã kiểm tra quyết định nghỉ tạm thời, duyệt tạm dừng (T05)."), ct));

        await _dong.ChayAsync(await TaiKhoanAsync("6351079017", ct), _coSoId, sp => sp.GetRequiredService<IDonTuTongQuatService>().TaoAsync(
            hoSo["6351079017"], new DonTuTaoRequest(LoaiDon.TamDung, "C03: Đang chờ Phòng Đào tạo duyệt tạm dừng ĐATN để bảo lưu sang kỳ sau."), ct));

        // D05: 6351079038 nộp quyển -> GVHD không đồng ý -> PHAI_LAM_LAI (T12).
        await NopQuyenSachAsync(await TaiKhoanAsync("6351079038", ct), hoSo["6351079038"], "6351079038", ct);
        await _dong.ChayAsync(gvTheoMa["6351079038"].Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
            hoSo["6351079038"], new YKienGvhdRequest(false, "D05: Kết quả thực nghiệm chưa đạt, thiếu phân tích đánh giá mô hình.", null, null), ct));

        // D09: 6351071051 nộp quyển 10 ngày trước, GVĐD tqkhanh chưa đọc -> xuất hiện ở GvddTreHanAsync.
        var pb1051 = await NopQuyenSachAsync(await TaiKhoanAsync("6351071051", ct), hoSo["6351071051"], "6351071051", ct);
        await _dong.ChayAsync(gvTheoMa["6351071051"].Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
            hoSo["6351071051"], new YKienGvhdRequest(true, null, 8.0m, null), ct));
        var pb1051Entity = await db.PhienBanQuyen.SingleAsync(x => x.Id == pb1051.Id, ct);
        pb1051Entity.NgayNop = clock.Now.UtcDateTime.AddDays(-10);
        await db.SaveChangesAsync(ct);

        // D06 + D13: 6351079039 sửa gấp vòng 1 -> nộp BanSuaGap v2 -> GVĐD đồng ý vòng 2 -> LaBanBaoVe = true -> xét bảo vệ DUOC_BAO_VE.
        var tk39 = await TaiKhoanAsync("6351079039", ct);
        await NopQuyenSachAsync(tk39, hoSo["6351079039"], "6351079039-v1", ct);
        await _dong.ChayAsync(gvTheoMa["6351079039"].Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
            hoSo["6351079039"], new YKienGvhdRequest(true, null, 8.5m, null), ct));
        await _dong.ChayAsync(gvTheoMa["6351079039"].Gvdd!, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
            hoSo["6351079039"], new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "D06: Sửa lại sơ đồ ERD và bảng kết quả chương 4.", 7.5m, clock.Today.AddDays(3)), ct));
        await NopQuyenSachAsync(tk39, hoSo["6351079039"], "6351079039-v2", ct);
        await _dong.ChayAsync(gvTheoMa["6351079039"].Gvdd!, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
            hoSo["6351079039"], new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, "Đã chỉnh sửa đầy đủ, đồng ý cho bảo vệ.", 8.5m, null), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DanhDauBanBaoVeAsync(hoSo["6351079039"], ct));

        // Nhóm 3 SV (6351071019, 6351079033, 6351079015) + T08 (6351079018) + T09 (6351079019): nộp quyển + GVHD/GVĐD đồng ý -> chạy XetBaoVe.
        foreach (var (ma, gvhd, gvdd) in new[]
        {
            ("6351071019", tpnha, ptmien),
            ("6351079033", tpnha, ptmien),
            ("6351079015", tpnha, ptmien),
            ("6351079018", gvTheoMa["6351079018"].Gvhd, gvTheoMa["6351079018"].Gvdd!),
            ("6351079019", gvTheoMa["6351079019"].Gvhd, gvTheoMa["6351079019"].Gvdd!),
        })
        {
            await NopQuyenSachAsync(await TaiKhoanAsync(ma, ct), hoSo[ma], ma, ct);
            await _dong.ChayAsync(gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
                hoSo[ma], new YKienGvhdRequest(true, null, 8.0m, null), ct));
            await _dong.ChayAsync(gvdd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
                hoSo[ma], new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, "Đạt yêu cầu đọc duyệt.", 8.0m, null), ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DanhDauBanBaoVeAsync(hoSo[ma], ct));
        }

        // Chạy xét bảo vệ trước khi 6351079031 nộp BanSuaGap vòng 2 (để 6351079031 giữ nguyên DA_NOP_QUYEN chờ GVĐD quyết định D08).
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IXetBaoVeBatchRunner>().ChayAsync(dotId, _pdt.TaiKhoanId, null, ct));

        // D08: 6351079031 sửa gấp vòng 1 -> SV nộp BanSuaGap v2 -> chờ GVĐD quyết định (không mở vòng 2 được).
        var tk31 = await TaiKhoanAsync("6351079031", ct);
        await NopQuyenSachAsync(tk31, hoSo["6351079031"], "6351079031-v1", ct);
        await _dong.ChayAsync(gvTheoMa["6351079031"].Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
            hoSo["6351079031"], new YKienGvhdRequest(true, null, 7.5m, null), ct));
        await _dong.ChayAsync(gvTheoMa["6351079031"].Gvdd!, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
            hoSo["6351079031"], new DocDuyetRequest(KetQuaDocDuyetLoai.SuaGap, "D08: Bổ sung kiểm thử tích hợp trong 3 ngày.", 6.5m, clock.Today.AddDays(3)), ct));
        await NopQuyenSachAsync(tk31, hoSo["6351079031"], "6351079031-v2", ct);
    }

    private async Task SeedCacHoiDongVaSauBaoVeAsync(long dotId, NguoiThucHien ndhien, NguoiThucHien tqhbang, NguoiThucHien tqkhanh,
        NguoiThucHien lnhieu, NguoiThucHien ttmanh, NguoiThucHien tdanh, NguoiThucHien pthy, NguoiThucHien tpnha, NguoiThucHien ptmien,
        CancellationToken ct)
    {
        var phong301 = await db.PhongBaoVe.Where(p => p.TenPhong.Contains("301")).Select(p => p.Id).SingleAsync(ct);
        var phong302 = await db.PhongBaoVe.Where(p => p.TenPhong.Contains("302")).Select(p => p.Id).SingleAsync(ct);
        var phong303 = await db.PhongBaoVe.Where(p => p.TenPhong.Contains("303")).Select(p => p.Id).SingleAsync(ct);

        // 1) Tạo các SV cho Hội đồng B (E09/E06/E07), C (E08/E12), E (T13/F02/F03/E10/E11/F05/F06/F07/G01-G05).
        var svE09 = await TaoSvMauAsync("6351079026", "Trần Hải Nam", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svE06Done = await TaoSvMauAsync("6351079027", "Lê Thị Ngọc", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svE06Cho = await TaoSvMauAsync("6351079028", "Nguyễn Đức Tài", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svE07 = await TaoSvMauAsync("6351079029", "Võ Minh Khoa", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var svE12 = await TaoSvMauAsync("6351079030", "Trịnh Minh Quân", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);

        var svT13 = await TaoSvMauAsync("6351079022", "Nguyễn Tấn Phát", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 2.95m, ct: ct);
        var svF03 = await TaoSvMauAsync("6351079023", "Phạm Thị Hồng Nhung", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 2.65m, ct: ct);
        var svF06 = await TaoSvMauAsync("6351079024", "Lê Văn Cường", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 3.15m, ct: ct);
        var svF07 = await TaoSvMauAsync("6351079025", "Đặng Thùy Trang", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 2.80m, ct: ct);
        var svG02 = await TaoSvMauAsync("6351079040", "Trần Thanh Bình", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 1.95m, ct: ct); // Đạt ĐATN, GPA cuối < 2.00
        var svG03 = await TaoSvMauAsync("6351079041", "Nguyễn Hải Nam", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 3.10m, ngoaiNgu: false, gdtc: null, ct: ct);
        var svG05b = await TaoSvMauAsync("6351079042", "Nguyễn Lê Duy", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 3.35m, ct: ct); // Kỷ luật cảnh cáo
        var svG05c = await TaoSvMauAsync("6351079043", "Bùi Ngọc Linh", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 3.68m, ct: ct); // Vi phạm liêm chính
        var svF02 = await TaoSvMauAsync("6351079044", "Lâm Lam Vũ", 63, _ctdtCnttId, kyCuoi: "2026.2", gpaChinhThuc: 3.25m, ct: ct);

        var sv1052 = await db.SinhVien.Where(s => s.MaSV == "6351071052").Select(s => s.Id).SingleAsync(ct); // E11
        var sv1054 = await db.SinhVien.Where(s => s.MaSV == "6351071054").Select(s => s.Id).SingleAsync(ct); // Xuất sắc (đã đẩy xét)
        var sv1067 = await db.SinhVien.Where(s => s.MaSV == "6351071067").Select(s => s.Id).SingleAsync(ct); // G05a học lại > 5%
        var sv1077 = await db.SinhVien.Where(s => s.MaSV == "6351071077").Select(s => s.Id).SingleAsync(ct); // G01 GVHD từ chối bản cuối

        // Cập nhật tiến độ cho G05a (9 TC học lại > 5% của 138 TC) và Xuất sắc (3.75) và G05b (kỷ luật Cảnh cáo).
        await CapNhatGpaVaChungChiAsync(sv1054, 3.75m, true, true, true, ct);
        await CapNhatGpaVaChungChiAsync(sv1067, 3.65m, true, true, true, ct);
        await BaoDamHocPhanDatAsync(sv1067, "U2-TAB1", ct);
        foreach (var maHp in new[] { "U2-TRR", "U2-XSTK", "U2-CSDL" })
        {
            db.BangDiem.Add(new BangDiem
            {
                SinhVienId = sv1067,
                HocPhanId = _hocPhan[maHp].Id,
                HocKy = "2025.2",
                LanHoc = 2,
                Diem10 = 7.5m,
                DiemChu = "B",
                Diem4 = 3.0m,
                TrangThaiDiem = TrangThaiDiem.Dat,
                NguonDongBo = "QLDT_UTC2",
                DongBoLuc = clock.Now.UtcDateTime,
            });
        }
        db.KyLuatSV.Add(new KyLuatSV
        {
            SinhVienId = svG05b,
            MucKyLuat = "CanhCao",
            TuNgay = clock.Today.AddDays(-60),
            DenNgay = null,
            DinhChiHocTap = false,
            TruyCuuHinhSu = false,
            NguonCTSV = "CTSV_UTC2",
        });
        await db.SaveChangesAsync(ct);

        long[] dsSvIds = [svE09, svE06Done, svE06Cho, svE07, svE12, svT13, svF03, svF06, svF07, sv1052, sv1054, svG02, svG03, sv1067, svG05b, svG05c, sv1077, svF02];
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().ThemHoSoAsync(
            dotId, dsSvIds.Select(id => new HoSoTrongDotRequest(id, _ctdtCnttId)).ToList(), ct));

        var hoSo = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dotId && dsSvIds.Contains(x.SinhVienId))
            .Select(x => new { x.SinhVien.MaSV, x.Id }).ToDictionaryAsync(x => x.MaSV, x => x.Id, ct);
        foreach (var id in hoSo.Values)
        {
            await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().XetLaiAsync(id, ct));
        }

        // Phân bổ đều GVHD/GVĐD qua 14 giảng viên CNTT để mỗi giảng viên giữ tải hợp lý.
        var nvthai = await TaiKhoanAsync("nvthai", ct);
        var ntduong = await TaiKhoanAsync("ntduong", ct);
        var lntung = await TaiKhoanAsync("lntung", ct);
        var gv013 = await TaiKhoanGvTheoMaAsync("GV013", ct);
        NguoiThucHien[] xoayGv =
        [
            ttmanh, tdanh, pthy, gv013, lntung, tqkhanh,
            lnhieu, ndhien, nvthai, ntduong, tqhbang, _tbmCntt,
        ];
        (string Ma, decimal Gvhd, decimal Gvdd)[] ds18 =
        [
            ("6351079026", 8.0m, 8.0m),
            ("6351079027", 8.0m, 8.0m),
            ("6351079028", 8.0m, 8.0m),
            ("6351079029", 7.5m, 7.5m),
            ("6351079030", 8.0m, 8.0m),
            ("6351079022", 7.0m, 7.0m), // T13: QT 7.0, BV 4.6 -> 5.6 DAT
            ("6351079023", 6.0m, 6.0m), // F03: QT 6.0, BV 4.7 -> 5.2 KHONG_DAT -> PHAI_LAM_LAI
            ("6351079024", 8.0m, 8.0m), // F06: sửa sau chốt
            ("6351079025", 7.5m, 7.5m), // F07 + F05
            ("6351071052", 8.5m, 8.0m), // E11
            ("6351071054", 9.0m, 9.0m), // Xuất sắc
            ("6351079040", 8.0m, 8.0m), // G02
            ("6351079041", 8.5m, 8.0m), // G03
            ("6351071067", 8.5m, 8.5m), // G05a
            ("6351079042", 8.5m, 8.5m), // G05b
            ("6351079043", 8.5m, 8.5m), // G05c
            ("6351071077", 8.5m, 8.0m), // G01
            ("6351079044", 8.0m, 8.0m),
        ];

        var phanCong18 = new Dictionary<string, (NguoiThucHien Gvhd, NguoiThucHien Gvdd, decimal Dgvhd, decimal Dgvdd)>();
        for (var i = 0; i < ds18.Length; i++)
        {
            var (ma, d1, d2) = ds18[i];
            var gvhd = xoayGv[i % xoayGv.Length];
            var gvdd = xoayGv[(i + 7) % xoayGv.Length];
            phanCong18[ma] = (gvhd, gvdd, d1, d2);

            var dt = await _dong.ChayAsync(gvhd, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
                new DeTaiTaoRequest(dotId, _bmCnttId, $"Đề tài bảo vệ {ma} – Giải pháp phần mềm UTC2",
                    $"Đề tài nghiên cứu và xây dựng hệ thống của sinh viên {ma}.", LoaiDeTai.HeThong), ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dt.Id, true, ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
                new PhanCongRequest(hoSo[ma], gvhd.GiangVienId!.Value, gvdd.GiangVienId, [], dt.Id, VuotQuotaXacNhan: true), ct));
        }

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().GhiNhanQuyetDinhAsync(
            dotId, new QuyetDinhGiaoRequest("QD010", new DateOnly(2026, 10, 11), null, hoSo.Values.ToList(), "Trưởng phòng Đào tạo"), ct));

        foreach (var id in hoSo.Values)
        {
            await ChuyenT04Async(id, ct);
        }

        foreach (var (ma, d1, d2) in ds18)
        {
            var pc = phanCong18[ma];
            await NopQuyenSachAsync(await TaiKhoanAsync(ma, ct), hoSo[ma], ma, ct);
            await _dong.ChayAsync(pc.Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().YKienGvhdAsync(
                hoSo[ma], new YKienGvhdRequest(true, null, d1, null), ct));
            await _dong.ChayAsync(pc.Gvdd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DocDuyetAsync(
                hoSo[ma], new DocDuyetRequest(KetQuaDocDuyetLoai.DongY, "Đồng ý cho bảo vệ.", d2, null), ct));
            await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IQuyenService>().DanhDauBanBaoVeAsync(hoSo[ma], ct));
        }

        // G05c (6351079043): nhập tay đạo văn 36% > 25% -> mở hồ sơ liêm chính -> PĐT kết luận CoViPham = true.
        var ktDaoVan = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyenService>().NhapTayDaoVanAsync(
            hoSo["6351079043"], new NhapTayDaoVanRequest("Turnitin", 36.0m), ct));
        var lc43Id = await db.HoSoLiemChinh.Where(x => x.SVTrongDotId == hoSo["6351079043"] && x.TrangThai == TrangThaiLiemChinh.DangXuLy)
            .Select(x => x.Id).SingleAsync(ct);
        var tepBcLc = await TaiTepMauAsync(_pdt, "bien-ban-xac-minh-dao-van.pdf", ct);
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().GhiNhanAsync(
            lc43Id, new LiemChinhGhiNhanRequest("Phát hiện sao chép 36% nội dung Chương 2 không trích dẫn nguồn."), ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().DinhKemAsync(
            lc43Id, new LiemChinhDinhKemRequest(tepBcLc), ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoSoLiemChinhService>().KetLuanAsync(
            lc43Id, new LiemChinhKetLuanRequest(true, "Kết luận vi phạm liêm chính học thuật (G05: xem xét hạ hạng tốt nghiệp)."), ct));

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IXetBaoVeBatchRunner>().ChayAsync(dotId, _pdt.TaiKhoanId, null, ct));

        // 2) Bổ sung vào Hội đồng HD002 (đang mở phiên DaMoPhien): Ca 4 hôm nay -> E09/E10/F04, E06 đã duyệt, E06 chờ PĐT duyệt, E07 vắng không lý do.
        var hdBId = await db.HoiDong.Where(x => x.DotId == dotId && x.MaHD == "HD002").Select(x => x.Id).SingleAsync(ct);
        var lichHdB = await db.LichBaoVe.Where(x => x.HoiDongId == hdBId).OrderBy(x => x.ThuTu).FirstAsync(ct);
        var ngayHdB = lichHdB.NgayBaoVe;
        await _dong.ChayAsync(_giaoVu, _coSoId, sp => sp.GetRequiredService<ILichBaoVeService>().LuuAsync(dotId, new LuuLichBaoVeRequest([
            new SuatLichRequest(hdBId, hoSo["6351079026"], phong302, ngayHdB, 4, 1),
            new SuatLichRequest(hdBId, hoSo["6351079027"], phong302, ngayHdB, 4, 2),
            new SuatLichRequest(hdBId, hoSo["6351079028"], phong302, ngayHdB, 4, 3),
            new SuatLichRequest(hdBId, hoSo["6351079029"], phong302, ngayHdB, 4, 4),
        ]), ct));

        var lichBMap = await db.LichBaoVe.Where(x => x.HoiDongId == hdBId && x.Ca == 4).ToDictionaryAsync(x => x.SVTrongDotId, x => x.Id, ct);

        // E09 + E10 chưa xác nhận + F04 trên 6351079026 (2/3 phiếu: 8.0 và 5.5 có cờ SVKhongGiaiTrinhDuoc = true).
        await _dong.ChayAsync(lnhieu, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(
            lichBMap[hoSo["6351079026"]], new LuuPhieuDiemRequest(8.0m, "Trình bày tốt phần giao diện.", false), ct));
        await _dong.ChayAsync(lnhieu, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichBMap[hoSo["6351079026"]], ct));
        await _dong.ChayAsync(ttmanh, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(
            lichBMap[hoSo["6351079026"]], new LuuPhieuDiemRequest(5.5m, "E09: Sinh viên không giải trình được số liệu thực nghiệm Chương 4.", SVKhongGiaiTrinhDuoc: true), ct));
        await _dong.ChayAsync(ttmanh, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichBMap[hoSo["6351079026"]], ct));

        // E06 đã duyệt: 6351079027 -> HOAN_BAO_VE (bảo vệ bù).
        var tepMinhChung = await TaiTepMauAsync(_pdt, "giay-nhap-vien-6351079027.pdf", ct);
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IMoPhienService>().GhiVangAsync(
            lichBMap[hoSo["6351079027"]], new GhiVangRequest(true, "E06: Sinh viên nhập viện cấp cứu ngày bảo vệ (có giấy xác nhận bệnh viện).", tepMinhChung), ct));

        // E06 SV đã nộp minh chứng chờ PĐT duyệt: 6351079028 -> CoMinhChungChoDuyet = true.
        var tk28 = await TaiKhoanAsync("6351079028", ct);
        await _dong.ChayAsync(tk28, _coSoId, sp => sp.GetRequiredService<IMoPhienService>().NopMinhChungAsync(
            lichBMap[hoSo["6351079028"]], new MemoryStream(PdfMauSach("Minh chung E06 6351079028")), "giay-xac-nhan-benh-vien.pdf", "application/pdf",
            new NopMinhChungRequest("E06: Sốt xuất huyết điều trị nội trú, xin bảo vệ bù."), ct));

        // E07 vắng không lý do: 6351079029 -> điểm bảo vệ 0 -> PHAI_LAM_LAI.
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IMoPhienService>().GhiVangAsync(
            lichBMap[hoSo["6351079029"]], new GhiVangRequest(false, "E07: Sinh viên vắng mặt tại buổi bảo vệ không có lý do.", null), ct));

        // 3) Hội đồng E (DaChot): chứa T13, F03, E10+F06+F05, F07+F05, E11, Xuất sắc, G02, G03, G05a/b/c, G01, F02.
        string[] maSvHdE = ["6351079022", "6351079023", "6351079024", "6351079025", "6351071052", "6351071054",
            "6351079040", "6351079041", "6351071067", "6351079042", "6351079043", "6351071077", "6351079044"];
        var hoSoE = maSvHdE.ToDictionary(m => m, m => hoSo[m]);

        var hdE = await _dong.ChayAsync(_ldkCntt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().TaoAsync(dotId,
            new HoiDongTaoRequest(_khoaCnttId, "HD005", "Hội đồng 5 – Tổng hợp điểm & sau bảo vệ (đã chốt)", HinhThucBaoVe.TrucTiep, null, [
                new(ndhien.GiangVienId!.Value, ChucDanhHoiDong.ChuTich),
                new(tqhbang.GiangVienId!.Value, ChucDanhHoiDong.ThuKy),
                new(tqkhanh.GiangVienId!.Value, ChucDanhHoiDong.UyVien),
            ]), ct));
        var scanHdE = await TaiTepMauAsync(_pdt, "qd-thanh-lap-hd-e.pdf", ct);
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().GhiNhanQuyetDinhAsync(
            hdE.Id, new GhiNhanQuyetDinhHoiDongRequest("QD011", new DateOnly(2026, 11, 21), scanHdE, "Trưởng phòng Đào tạo"), ct));

        var ngayHdE = clock.Today.AddDays(-2);
        var suatE = maSvHdE.Select((m, idx) => new SuatLichRequest(hdE.Id, hoSoE[m], phong301, ngayHdE, (byte)(1 + idx / 4), idx % 4 + 1)).ToList();
        await _dong.ChayAsync(_giaoVu, _coSoId, sp => sp.GetRequiredService<ILichBaoVeService>().LuuAsync(dotId, new LuuLichBaoVeRequest(suatE), ct));
        var lichEMap = await db.LichBaoVe.Where(x => x.HoiDongId == hdE.Id).ToDictionaryAsync(x => x.SVTrongDotId, x => x.Id, ct);

        var tvE = hdE.ThanhViens.ToList();
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IMoPhienService>().MoPhienAsync(hdE.Id,
            new MoPhienRequest(tvE.Select(tv => new ThamDuRequest(tv.Id, true)).ToList()), ct));

        var tvUyVienEId = tvE.Single(t => t.ChucDanh == ChucDanhHoiDong.UyVien).Id;
        foreach (var ma in maSvHdE)
        {
            var lichId = lichEMap[hoSoE[ma]];
            var (d1, d2, d3) = ma switch
            {
                "6351079022" => (4.6m, 4.6m, 4.6m), // T13: 0.4*7.0 + 0.6*4.6 = 5.56 -> 5.6 (DAT)
                "6351079023" => (4.7m, 4.7m, 4.7m), // F03: 0.4*6.0 + 0.6*4.7 = 5.22 -> 5.2 (D+ KHONG_DAT)
                "6351079024" => (9.0m, 6.5m, 8.5m), // E10: chênh lệch 2.5 >= 2.0
                "6351079025" => (7.5m, 7.5m, 7.5m), // F07: vi phạm -25%
                _ => (8.5m, 8.0m, 8.5m),
            };

            await _dong.ChayAsync(ndhien, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(
                lichId, new LuuPhieuDiemRequest(d1, "Nhận xét của Chủ tịch Hội đồng."), ct));
            await _dong.ChayAsync(ndhien, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichId, ct));

            await _dong.ChayAsync(tqhbang, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(
                lichId, new LuuPhieuDiemRequest(d2, "Nhận xét của Thư ký Hội đồng."), ct));
            await _dong.ChayAsync(tqhbang, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichId, ct));

            if (ma == "6351071052")
            {
                // E11: Thư ký nhập hộ cho Ủy viên.
                await _dong.ChayAsync(tqhbang, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().NhapHoAsync(
                    lichId, tvUyVienEId, new LuuPhieuDiemRequest(d3, "E11: Thư ký nhập hộ phiếu điểm của Ủy viên."), ct));
            }
            else
            {
                await _dong.ChayAsync(tqkhanh, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(
                    lichId, new LuuPhieuDiemRequest(d3, "Nhận xét của Ủy viên Hội đồng."), ct));
                await _dong.ChayAsync(tqkhanh, _coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichId, ct));
            }

            await _dong.ChayAsync(tqhbang, _coSoId, sp => sp.GetRequiredService<IBienBanService>().LapAsync(
                lichId, new LapBienBanRequest($"Biên bản bảo vệ SV {ma} tại HD005."), ct));
            if (ma == "6351079024")
            {
                // E10: Chủ tịch xác nhận chênh lệch 2.5 điểm trước khi chốt.
                await _dong.ChayAsync(ndhien, _coSoId, sp => sp.GetRequiredService<IBienBanService>().XacNhanAsync(lichId, ct));
            }
        }

        // F07: ghi nhận vi phạm -25% trên buổi bảo vệ của 6351079025.
        var lichF07 = await db.LichBaoVe.SingleAsync(x => x.Id == lichEMap[hoSoE["6351079025"]], ct);
        lichF07.TruDiemViPhamPct = 25.0m;
        lichF07.GhiChu = "F07: Khiển trách vì mang tài liệu trái quy định vào phòng bảo vệ (-25% điểm bảo vệ).";
        await db.SaveChangesAsync(ct);

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IChotDiemService>().ChotAsync(hdE.Id, ct));

        // F05 + F06: 6351079024 phúc khảo đã giải quyết kèm QĐ sửa điểm QD012; 6351079025 phúc khảo đang chờ xử lý.
        var pk24Id = await _dong.ChayAsync(await TaiKhoanAsync("6351079024", ct), _coSoId, sp => sp.GetRequiredService<IPhucKhaoService>().TaoAsync(
            hoSoE["6351079024"], "F05: Đề nghị kiểm tra lại điểm đọc duyệt GVĐD sau bảo vệ.", ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<ISuaDiemSauChotService>().SuaAsync(dotId, hoSoE["6351079024"],
            new SuaDiemSauChotRequest("QD012", clock.Today, "F06: Điều chỉnh điểm GVĐD sau phúc khảo từ 8,0 lên 8,5.", null, 8.5m, null), ct));
        var donPk24 = await db.DonTu.SingleAsync(x => x.Id == pk24Id, ct);
        donPk24.TrangThai = TrangThaiDonTu.DaDuyet;
        donPk24.KetQuaXuLy = "Đã ban hành quyết định sửa điểm số QD012.";
        donPk24.NguoiXuLyId = _pdt.TaiKhoanId;
        donPk24.NgayXuLy = clock.Now.UtcDateTime;
        await db.SaveChangesAsync(ct);

        await _dong.ChayAsync(await TaiKhoanAsync("6351079025", ct), _coSoId, sp => sp.GetRequiredService<IPhucKhaoService>().TaoAsync(
            hoSoE["6351079025"], "F05: Đơn phúc khảo đang chờ Phòng Đào tạo xem xét xử lý.", ct));

        // Bản cuối sau bảo vệ: 6 SV HOAN_TAT + 1 SV (6351071077) bị GVHD từ chối yêu cầu nộp lại.
        foreach (var ma in new[] { "6351071054", "6351079040", "6351079041", "6351071067", "6351079042", "6351079043" })
        {
            var pb = await _dong.ChayAsync(await TaiKhoanAsync(ma, ct), _coSoId, sp => sp.GetRequiredService<IQuyenService>().NopBanCuoiAsync(
                hoSoE[ma], new MemoryStream(PdfMauSach($"Bản cuối {ma}")), $"ban-cuoi-{ma}.pdf", "application/pdf", ct));
            await _dong.ThucHienAsync(phanCong18[ma].Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().BanCuoiGvhdXacNhanAsync(
                pb.Id, new BanCuoiXacNhanRequest(true, "Đạt yêu cầu bản cuối lưu thư viện."), ct));
            await _dong.ChayAsync(_thuVien, _coSoId, sp => sp.GetRequiredService<IQuyenService>().ThuVienTiepNhanBanCuoiAsync(pb.Id, ct));
        }

        // G01: 6351071077 nộp bản cuối -> GVHD không đồng ý (yêu cầu nộp lại) -> giữ CHO_BAN_CUOI.
        var pb1077 = await _dong.ChayAsync(await TaiKhoanAsync("6351071077", ct), _coSoId, sp => sp.GetRequiredService<IQuyenService>().NopBanCuoiAsync(
            hoSoE["6351071077"], new MemoryStream(PdfMauSach("Bản cuối 6351071077")), "ban-cuoi-6351071077.pdf", "application/pdf", ct));
        await _dong.ThucHienAsync(phanCong18["6351071077"].Gvhd, _coSoId, sp => sp.GetRequiredService<IQuyenService>().BanCuoiGvhdXacNhanAsync(
            pb1077.Id, new BanCuoiXacNhanRequest(false, "Bản cuối thiếu phụ lục mã nguồn và danh mục hình vẽ, đề nghị chỉnh sửa và nộp lại."), ct));

        // Đẩy xét tốt nghiệp lượt thứ nhất thêm 6351071054 để thấy danh sách đã đẩy xét.
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IXetTotNghiepService>().DayXetAsync(
            dotId, new DayXetRequest([hoSoE["6351071054"]], false), ct));

        // 4) Hội đồng HD003 (TrucTuyen E08, 5 TV, DaDuyet chưa mở phiên, có thay thành viên E04, có 1 SV E12 phát sinh kỷ luật).
        var hdC = await _dong.ChayAsync(_ldkCntt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().TaoAsync(dotId,
            new HoiDongTaoRequest(_khoaCnttId, "HD003", "Hội đồng 3 – Bảo vệ trực tuyến (E08, chờ mở phiên)",
                HinhThucBaoVe.TrucTuyen, "https://meet.utc2.edu.vn/datn-hd003", [
                    new(ndhien.GiangVienId!.Value, ChucDanhHoiDong.ChuTich),
                    new(tqhbang.GiangVienId!.Value, ChucDanhHoiDong.ThuKy),
                    new(tqkhanh.GiangVienId!.Value, ChucDanhHoiDong.UyVien),
                    new(ttmanh.GiangVienId!.Value, ChucDanhHoiDong.UyVien),
                    new(pthy.GiangVienId!.Value, ChucDanhHoiDong.UyVien),
                ]), ct));
        await _dong.ChayAsync(_ldkCntt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().CapNhatTrucTuyenAsync(
            hdC.Id, new HoiDongTrucTuyenRequest(HinhThucBaoVe.TrucTuyen, "https://meet.utc2.edu.vn/datn-hd003",
                hdC.ThanhViens.Select(tv => new TrucTuyenThanhVienRequest(tv.Id, true)).ToList()), ct));
        var scanHdC = await TaiTepMauAsync(_pdt, "qd-thanh-lap-hd-c.pdf", ct);
        hdC = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().GhiNhanQuyetDinhAsync(
            hdC.Id, new GhiNhanQuyetDinhHoiDongRequest("QD013", new DateOnly(2026, 11, 22), scanHdC, "Trưởng phòng Đào tạo"), ct));

        // E04: Thay thành viên pthy bằng tdanh kèm QĐ thay thế.
        var tvPthyId = hdC.ThanhViens.Single(t => t.GiangVienId == pthy.GiangVienId!.Value).Id;
        var scanThayTv = await TaiTepMauAsync(_pdt, "qd-thay-tv-hd-c.pdf", ct);
        hdC = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().ThayThanhVienAsync(
            hdC.Id, new ThayThanhVienRequest(tvPthyId, tdanh.GiangVienId!.Value, "E04: Giảng viên Phan Thanh Hy đi công tác đột xuất.",
                "QD014", clock.Today, scanThayTv), ct));
        // Cập nhật đồng ý trực tuyến cho thành viên thay thế mới (DongYTrucTuyen = true) để sẵn sàng mở phiên E08.
        var tvMoi = await db.ThanhVienHoiDong.Where(t => t.HoiDongId == hdC.Id && t.GiangVienId == tdanh.GiangVienId!.Value).SingleAsync(ct);
        tvMoi.DongYTrucTuyen = true;
        await db.SaveChangesAsync(ct);

        // Xếp lịch vào HD003 (chờ mở phiên): 2 SV nhóm 3 SV (6351071019, 6351079033) + SV E12 (6351079030).
        var hs1019Id = await db.SVTrongDot.Where(x => x.DotId == dotId && x.SinhVien.MaSV == "6351071019").Select(x => x.Id).SingleAsync(ct);
        var hs9033Id = await db.SVTrongDot.Where(x => x.DotId == dotId && x.SinhVien.MaSV == "6351079033").Select(x => x.Id).SingleAsync(ct);
        var ngayHdC = clock.Today.AddDays(2);
        await _dong.ChayAsync(_giaoVu, _coSoId, sp => sp.GetRequiredService<ILichBaoVeService>().LuuAsync(dotId, new LuuLichBaoVeRequest([
            new SuatLichRequest(hdC.Id, hs1019Id, phong303, ngayHdC, 1, 1),
            new SuatLichRequest(hdC.Id, hs9033Id, phong303, ngayHdC, 1, 2),
            new SuatLichRequest(hdC.Id, hoSo["6351079030"], phong303, ngayHdC, 1, 3),
        ]), ct));

        // E12 / C06: Phát sinh kỷ luật đình chỉ cho 6351079030 SAU KHI đã được DUOC_BAO_VE và xếp lịch -> bấm Mở phiên HD003 sẽ tự rút khỏi lịch!
        db.KyLuatSV.Add(new KyLuatSV
        {
            SinhVienId = svE12,
            MucKyLuat = "DinhChiCoThoiHan",
            TuNgay = clock.Today,
            DenNgay = clock.Today.AddDays(90),
            DinhChiHocTap = true,
            TruyCuuHinhSu = false,
            NguonCTSV = "CTSV_UTC2",
        });
        await db.SaveChangesAsync(ct);

        // 5) Hội đồng HD004 (Nhap): Lãnh đạo Khoa vừa đề xuất, chưa có QĐ thành lập.
        await _dong.ChayAsync(_ldkCntt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().TaoAsync(dotId,
            new HoiDongTaoRequest(_khoaCnttId, "HD004", "Hội đồng 4 – Đề xuất mới (Nháp, chờ QĐ)", HinhThucBaoVe.TrucTiep, null, [
                new(ndhien.GiangVienId!.Value, ChucDanhHoiDong.ChuTich),
                new(tqhbang.GiangVienId!.Value, ChucDanhHoiDong.ThuKy),
                new(tqkhanh.GiangVienId!.Value, ChucDanhHoiDong.UyVien),
            ]), ct));
    }

    private async Task SeedQuyetDinhBoSungAsync(long dotId, CancellationToken ct)
    {
        var qdGiaoGoc = await db.QuyetDinh.Where(x => x.CoSoId == _coSoId && x.SoQuyetDinh == "QD001")
            .Select(x => x.Id).SingleAsync(ct);
        var qdDc = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().DieuChinhAsync(
            qdGiaoGoc, new QuyetDinhDieuChinhRequest("QD016", clock.Today, "Trưởng phòng Đào tạo",
                "Quyết định điều chỉnh danh sách giao ĐATN đợt 10/2026."), ct));
        var scanDc = await TaiTepMauAsync(_pdt, "qd-dieu-chinh-01.pdf", ct);
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().GanFileScanAsync(qdDc.Id, scanDc, ct));
        var hsChoGan = await db.SVTrongDot.Where(x => x.DotId == dotId && x.SinhVien.MaSV == "6351071054").Select(x => x.Id).SingleAsync(ct);
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().GanDoiTuongAsync(
            qdDc.Id, new QuyetDinhGanDoiTuongRequest(hsChoGan, null, null, null), ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().BanHanhAsync(qdDc.Id, ct));

        var qdNhap2 = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().TaoAsync(
            new QuyetDinhTaoRequest(_coSoId, "QD017", clock.Today, LoaiQuyetDinh.GiaoDATN, "Trưởng phòng Đào tạo", null,
                "Quyết định nháp đã gắn đối tượng mẫu (có thể thêm/bớt đối tượng hoặc ban hành)."), ct));
        var hsNhap = await db.SVTrongDot.Where(x => x.DotId == dotId && x.SinhVien.MaSV == "6351079022").Select(x => x.Id).SingleAsync(ct);
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IQuyetDinhQuanLyService>().GanDoiTuongAsync(
            qdNhap2.Id, new QuyetDinhGanDoiTuongRequest(hsNhap, null, null, null), ct));
    }

    // ------------------------------------------------------------------ 4. Đợt kế tiếp DATN-T03-2027 (Mo)

    private async Task SeedDotKeT03_2027Async(long dotKeId, long dotChinhId, CancellationToken ct)
    {
        var tpnha = await TaiKhoanAsync("tpnha", ct);
        var ptmien = await TaiKhoanAsync("ptmien", ct);
        var tqhbang = await TaiKhoanAsync("tqhbang", ct);

        // 1) Hai hồ sơ đăng ký làm lại (13.3 / A21) thông qua LamLaiService thật:
        //    - 6351079020 (LanLamLai = 2, từ đợt 10/2026) -> giữ CHO_XET đủ ĐK chưa có đề tài để demo Gợi ý phân công (B05).
        //    - 6351079023 (LanLamLai = 1, trượt 5,2 D+ ở đợt 10/2026) -> giao đề tài + QĐ -> giữ DA_GIAO (vì 01/03/2027 > Today).
        var hs20CuId = await db.SVTrongDot.Where(x => x.DotId == dotChinhId && x.SinhVien.MaSV == "6351079020").Select(x => x.Id).SingleAsync(ct);
        var hs23CuId = await db.SVTrongDot.Where(x => x.DotId == dotChinhId && x.SinhVien.MaSV == "6351079023").Select(x => x.Id).SingleAsync(ct);
        var hs20MoiId = await _dong.ChayAsync(await TaiKhoanAsync("6351079020", ct), _coSoId,
            sp => sp.GetRequiredService<ILamLaiService>().DangKyAsync(hs20CuId, new DangKyLamLaiRequest(dotKeId), ct));
        var hs23MoiId = await _dong.ChayAsync(await TaiKhoanAsync("6351079023", ct), _coSoId,
            sp => sp.GetRequiredService<ILamLaiService>().DangKyAsync(hs23CuId, new DangKyLamLaiRequest(dotKeId), ct));

        // 2) Bốn SV mới cho đợt 03/2027: DA_GIAO + đơn DoiDeTai (B09), SV tự đề xuất Nhap (B04), SV tự đề xuất ChoDuyet (B04), SV đăng ký nguyện vọng (B05).
        var sv45 = await TaoSvMauAsync("6351079045", "Trần Hoàng Long", 63, _ctdtCnttId, kyCuoi: "2026.2", ct: ct);
        var sv46 = await TaoSvMauAsync("6351079046", "Nguyễn Thùy Dung", 64, _ctdtCnttId, kyCuoi: "2027.2", ct: ct);
        var sv47 = await TaoSvMauAsync("6351079047", "Đỗ Hữu Tài", 64, _ctdtCnttId, kyCuoi: "2027.2", ct: ct);
        var sv48 = await TaoSvMauAsync("6351079048", "Phạm Anh Thư", 64, _ctdtCnttId, kyCuoi: "2027.2", ct: ct);

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().ThemHoSoAsync(dotKeId, [
            new HoSoTrongDotRequest(sv45, _ctdtCnttId),
            new HoSoTrongDotRequest(sv46, _ctdtCnttId),
            new HoSoTrongDotRequest(sv47, _ctdtCnttId),
            new HoSoTrongDotRequest(sv48, _ctdtCnttId),
        ], ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IXetGiaoBatchRunner>().ChayAsync(dotKeId, _pdt.TaiKhoanId, null, ct));

        var hoSoKe = await db.SVTrongDot.AsNoTracking().Where(x => x.DotId == dotKeId)
            .Select(x => new { x.SinhVien.MaSV, x.Id }).ToDictionaryAsync(x => x.MaSV, x => x.Id, ct);

        // Đề tài ở đủ trạng thái: DaDuyet (cho phân công & nguyện vọng), ChoDuyet trùng tên năm trước (B10), TuChoi.
        var dtDaDuyet1 = await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotKeId, _bmCnttId, "Xây dựng hệ thống phân tích log an ninh mạng",
                "Đề tài đã duyệt sẵn sàng phân công trong đợt 03/2027.", LoaiDeTai.HeThong), ct));
        var dtDaDuyet2 = await _dong.ChayAsync(ptmien, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotKeId, _bmCnttId, "Ứng dụng AI hỗ trợ kiểm tra code và phát hiện lỗi bảo mật",
                "Đề tài đã duyệt của ThS. Phạm Thị Miên.", LoaiDeTai.CheTao), ct));
        var dtDaDuyet3 = await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotKeId, _bmCnttId, "Hệ thống điều phối giao hàng thông minh đa kho",
                "Đề tài mở cho sinh viên đăng ký nguyện vọng đợt 03/2027.", LoaiDeTai.HeThong), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dtDaDuyet1.Id, true, ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dtDaDuyet2.Id, true, ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dtDaDuyet3.Id, true, ct));

        // B10: Đề tài trùng tên với DATN-T03-2026 -> CanhBaoTrung = true, giữ ở ChoDuyet để TBM thấy cảnh báo trùng.
        await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotKeId, _bmCnttId, "Xây dựng hệ thống quản lý đồ án tốt nghiệp UTC2",
                "B10: Đề tài trùng tên với đợt HK2 2025–2026 để kích hoạt cảnh báo trùng.", LoaiDeTai.HeThong), ct));

        // Đề tài TuChoi.
        var dtTuChoi = await _dong.ChayAsync(ptmien, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvDeXuatAsync(
            new DeTaiTaoRequest(dotKeId, _bmCnttId, "Website bán hàng tĩnh cơ bản (Không đạt mức ĐATN)",
                "Đề tài mẫu minh họa trạng thái bị Bộ môn từ chối.", LoaiDeTai.LyThuyet), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().BoMonDuyetAsync(dtTuChoi.Id, false, ct));

        // Giao đề tài + QĐ giao cho 6351079023 (làm lại lần 1) và 6351079045 -> giữ trạng thái DA_GIAO.
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
            new PhanCongRequest(hs23MoiId, tpnha.GiangVienId!.Value, tqhbang.GiangVienId, [], dtDaDuyet1.Id, false), ct));
        await _dong.ChayAsync(_tbmCntt, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().PhanCongAsync(
            new PhanCongRequest(hoSoKe["6351079045"], ptmien.GiangVienId!.Value, tqhbang.GiangVienId, [], dtDaDuyet2.Id, false), ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IDotDATNService>().GhiNhanQuyetDinhAsync(
            dotKeId, new QuyetDinhGiaoRequest("QD018", new DateOnly(2027, 2, 20), null,
                [hs23MoiId, hoSoKe["6351079045"]], "Trưởng phòng Đào tạo"), ct));

        // B09: 6351079045 gửi đơn DoiDeTai đang ChoXuLy (trước hạn M1 2027-03-28 để TBM duyệt được).
        await _dong.ChayAsync(await TaiKhoanAsync("6351079045", ct), _coSoId, sp => sp.GetRequiredService<IDeTaiService>().TaoDonDieuChinhAsync(
            hoSoKe["6351079045"], new DonDieuChinhTaoRequest(LoaiDon.DoiDeTai, "B09: Xin điều chỉnh tên đề tài sang hướng phân tích lỗ hổng hợp đồng thông minh."), ct));

        // B04: 6351079046 tự đề xuất đề tài (Nhap - chờ GV tpnha xác nhận); 6351079047 tự đề xuất (đã GV xác nhận -> ChoDuyet chờ TBM).
        await _dong.ChayAsync(await TaiKhoanAsync("6351079046", ct), _coSoId, sp => sp.GetRequiredService<IDeTaiService>().SvDeXuatAsync(
            new SvDeXuatRequest(hoSoKe["6351079046"], tpnha.GiangVienId!.Value, "B04: Xây dựng hệ thống gợi ý lộ trình học tập cá nhân hóa",
                "Đề tài do sinh viên tự đề xuất đang chờ GVHD xác nhận.", LoaiDeTai.HeThong), ct));
        var dtSv47 = await _dong.ChayAsync(await TaiKhoanAsync("6351079047", ct), _coSoId, sp => sp.GetRequiredService<IDeTaiService>().SvDeXuatAsync(
            new SvDeXuatRequest(hoSoKe["6351079047"], tpnha.GiangVienId!.Value, "B04: Nền tảng giám sát chất lượng không khí dùng LoRaWAN",
                "Đề tài do sinh viên tự đề xuất đã được GVHD đồng ý, chờ Trưởng Bộ môn duyệt.", LoaiDeTai.CheTao), ct));
        await _dong.ChayAsync(tpnha, _coSoId, sp => sp.GetRequiredService<IDeTaiService>().GvXacNhanSvDeXuatAsync(dtSv47.Id, true, ct));

        // B05: 6351079048 đăng ký nguyện vọng vào dtDaDuyet3 (ChoDuyet). 6351079020 (hs20MoiId) giữ trống để dùng Gợi ý phân công.
        await _dong.ChayAsync(await TaiKhoanAsync("6351079048", ct), _coSoId, sp => sp.GetRequiredService<IDeTaiService>().DangKyNguyenVongAsync(
            hoSoKe["6351079048"], new NguyenVongRequest([dtDaDuyet3.Id]), ct));
    }

    // ------------------------------------------------------------------ Helpers

    private async Task ChuyenT04Async(long svTrongDotId, CancellationToken ct)
    {
        var rv = Convert.ToBase64String(await db.SVTrongDot.Where(x => x.Id == svTrongDotId).Select(x => x.RowVersion).SingleAsync(ct));
        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IWorkflowService>().TransitionHeThongAsync(
            svTrongDotId, new WorkflowTransitionRequest(rv, MaChuyen: "T04", LyDo: "Đến ngày bắt đầu đợt."), ct));
    }

    private async Task<PhienBanQuyenItem> NopQuyenSachAsync(NguoiThucHien sv, long hoSoId, string nhan, CancellationToken ct) =>
        await _dong.ChayAsync(sv, _coSoId, sp => sp.GetRequiredService<IQuyenService>().NopQuyenAsync(
            hoSoId, new MemoryStream(PdfMauSach($"Quyển ĐATN {nhan}")), $"quyen-{nhan}.pdf", "application/pdf", ct: ct));

    private async Task<long> TaiTepMauAsync(NguoiThucHien nguoi, string tenFile, CancellationToken ct)
    {
        var kq = await _dong.ChayAsync(nguoi, _coSoId, sp => sp.GetRequiredService<ITepTaiLenService>().TaiLenAsync(
            new MemoryStream(PdfMauSach(tenFile)), tenFile, "application/pdf", ct));
        return kq.TepId;
    }

    /// <summary>Tạo PDF mẫu sao cho bộ quét đạo văn giả lập SHA-256 % 41 ≤ 20% (tránh mở nhầm hồ sơ liêm chính).</summary>
    private static byte[] PdfMauSach(string noiDung)
    {
        var clean = System.Text.RegularExpressions.Regex.Replace(noiDung, "[^\\x20-\\x7E]", "?");
        for (var salt = 0; salt < 1000; salt++)
        {
            var bytes = Encoding.ASCII.GetBytes($"%PDF-1.4\n% {clean} #{salt}\n%%EOF\n");
            var hash = SHA256.HashData(bytes);
            if (BitConverter.ToUInt32(hash, 0) % 41 <= 20)
            {
                return bytes;
            }
        }
        return Encoding.ASCII.GetBytes($"%PDF-1.4\n% {clean}\n%%EOF\n");
    }

    private async Task<long> TaoSvMauAsync(
        string maSV,
        string hoTen,
        int khoaHoc,
        long ctdtId,
        string kyCuoi,
        TrangThaiHocTap trangThaiHocTap = TrangThaiHocTap.DangHoc,
        decimal? gpaChinhThuc = null,
        bool? ngoaiNgu = true,
        bool? gdqp = true,
        bool? gdtc = true,
        string[]? rot = null,
        string[]? dangHoc = null,
        string[]? diemI = null,
        string[]? diemX = null,
        string[]? diemR = null,
        string[]? boQua = null,
        CancellationToken ct = default)
    {
        var daCo = await db.SinhVien.Where(s => s.MaSV == maSV).Select(s => (long?)s.Id).SingleOrDefaultAsync(ct);
        if (daCo is { } idCo)
        {
            return idCo;
        }

        var now = clock.Now.UtcDateTime;
        var namNhapHoc = 1959 + khoaHoc;
        var sv = new SinhVien
        {
            MaSV = maSV,
            HoTen = hoTen,
            NgaySinh = new DateOnly(1941 + khoaHoc, 5, 15),
            KhoaHoc = khoaHoc,
            CTDTId = ctdtId,
            CoSoId = _coSoId,
            TrangThaiHocTap = trangThaiHocTap,
            NgayNhapHoc = new DateOnly(namNhapHoc, 9, 1),
            Email = $"{maSV}@sv.utc2.edu.vn",
            NguonDongBo = "QLDT_UTC2",
            DongBoLuc = now,
        };
        db.SinhVien.Add(sv);
        await db.SaveChangesAsync(ct);

        db.ThongTinTienDoSV.Add(new ThongTinTienDoSV
        {
            SinhVienId = sv.Id,
            KyCuoiKeHoach = kyCuoi,
            HanToiDa = new DateOnly(namNhapHoc + 8, 8, 31),
            DungTienDo = true,
            GpaChinhThuc = gpaChinhThuc,
            ChungChiNgoaiNgu = ngoaiNgu,
            ChungChiGDQP = gdqp,
            ChungChiGDTC = gdtc,
            NguonDongBo = "QLDT_UTC2",
            DongBoLuc = now,
        });

        var rotSet = (rot ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var dangSet = (dangHoc ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var iSet = (diemI ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var xSet = (diemX ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rSet = (diemR ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var boSet = (boQua ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var m in _bangDiemMau.Where(x => x.HocPhan.LoaiHP != LoaiHocPhan.DATN))
        {
            var ma = m.HocPhan.MaHP;
            if (boSet.Contains(ma))
            {
                continue;
            }

            var hk = DichHocKy(m.HocKy, 63 - khoaHoc);
            if (dangSet.Contains(ma))
            {
                db.BangDiem.Add(new BangDiem
                {
                    SinhVienId = sv.Id, HocPhanId = m.HocPhanId, HocKy = hk, LanHoc = 1,
                    Diem10 = null, DiemChu = "", Diem4 = 0m, TrangThaiDiem = TrangThaiDiem.DangHoc,
                    NguonDongBo = "QLDT_UTC2", DongBoLuc = now,
                });
                continue;
            }
            if (iSet.Contains(ma) || xSet.Contains(ma))
            {
                var tt = iSet.Contains(ma) ? TrangThaiDiem.I : TrangThaiDiem.X;
                db.BangDiem.Add(new BangDiem
                {
                    SinhVienId = sv.Id, HocPhanId = m.HocPhanId, HocKy = hk, LanHoc = 1,
                    Diem10 = null, DiemChu = tt.ToString(), Diem4 = 0m, TrangThaiDiem = tt,
                    NguonDongBo = "QLDT_UTC2", DongBoLuc = now,
                });
                continue;
            }
            if (rSet.Contains(ma))
            {
                db.BangDiem.Add(new BangDiem
                {
                    SinhVienId = sv.Id, HocPhanId = m.HocPhanId, HocKy = hk, LanHoc = 1,
                    Diem10 = null, DiemChu = "R", Diem4 = 0m, TrangThaiDiem = TrangThaiDiem.R,
                    NguonDongBo = "QLDT_UTC2", DongBoLuc = now,
                });
                continue;
            }

            var diem10 = rotSet.Contains(ma) ? 2.5m : (m.Diem10 ?? 7.5m);
            var (chu, he4) = ThangDiem.Quy(diem10);
            db.BangDiem.Add(new BangDiem
            {
                SinhVienId = sv.Id, HocPhanId = m.HocPhanId, HocKy = hk, LanHoc = 1,
                Diem10 = diem10, DiemChu = chu, Diem4 = he4,
                TrangThaiDiem = diem10 >= 4.0m ? TrangThaiDiem.Dat : TrangThaiDiem.Rot,
                NguonDongBo = "QLDT_UTC2", DongBoLuc = now,
            });
        }

        await TaoTaiKhoanSvAsync(sv, ct);
        return sv.Id;
    }

    private async Task TaoTaiKhoanSvAsync(SinhVien sv, CancellationToken ct)
    {
        if (await db.TaiKhoan.AnyAsync(t => t.TenDangNhap == sv.MaSV, ct))
        {
            await db.SaveChangesAsync(ct);
            return;
        }
        var tk = new TaiKhoan
        {
            TenDangNhap = sv.MaSV, Email = sv.Email, SinhVienId = sv.Id, LoaiTK = LoaiTaiKhoan.SV, ConHoatDong = true, MatKhauHash = _hashChung,
        };
        db.TaiKhoan.Add(tk);
        await db.SaveChangesAsync(ct);
        db.TaiKhoanVaiTro.Add(new TaiKhoanVaiTro { TaiKhoanId = tk.Id, VaiTroId = _vaiTro["SinhVien"], CoSoId = _coSoId });
        await db.SaveChangesAsync(ct);
    }

    private async Task CapNhatGpaVaChungChiAsync(long svId, decimal gpa, bool nn, bool gdqp, bool gdtc, CancellationToken ct)
    {
        var td = await db.ThongTinTienDoSV.SingleAsync(x => x.SinhVienId == svId, ct);
        td.GpaChinhThuc = gpa;
        td.ChungChiNgoaiNgu = nn;
        td.ChungChiGDQP = gdqp;
        td.ChungChiGDTC = gdtc;
    }

    private async Task BaoDamHocPhanDatAsync(long svId, string maHp, CancellationToken ct)
    {
        var hpId = _hocPhan[maHp].Id;
        if (await db.BangDiem.AnyAsync(b => b.SinhVienId == svId && b.HocPhanId == hpId && b.TrangThaiDiem == TrangThaiDiem.Dat, ct))
        {
            return;
        }
        db.BangDiem.Add(new BangDiem
        {
            SinhVienId = svId,
            HocPhanId = hpId,
            HocKy = "2024.2",
            LanHoc = 1,
            Diem10 = 8.0m,
            DiemChu = "B+",
            Diem4 = 3.5m,
            TrangThaiDiem = TrangThaiDiem.Dat,
            NguonDongBo = "QLDT_UTC2",
            DongBoLuc = clock.Now.UtcDateTime,
        });
    }

    private Task<long> TaoVaChotHoiDongAsync(long dotId, string maHd, string tenHd, string soQd, DateOnly ngayKy,
        long phongId, DateOnly ngayBv, IReadOnlyList<long> hoSoIds, NguoiThucHien ctHd, NguoiThucHien tkHd, NguoiThucHien uvHd,
        Func<long, int, decimal> diemFunc, CancellationToken ct) =>
        TaoVaChotNhieuNgayAsync(dotId, maHd, tenHd, soQd, ngayKy, phongId, ngayBv, hoSoIds, ctHd, tkHd, uvHd, diemFunc, ct);

    private async Task<long> TaoVaChotNhieuNgayAsync(long dotId, string maHd, string tenHd, string soQd, DateOnly ngayKy,
        long phongId, DateOnly ngayBv, IReadOnlyList<long> hoSoIds, NguoiThucHien ctHd, NguoiThucHien tkHd, NguoiThucHien uvHd,
        Func<long, int, decimal> diemFunc, CancellationToken ct)
    {
        var hd = await _dong.ChayAsync(_ldkCntt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().TaoAsync(dotId,
            new HoiDongTaoRequest(_khoaCnttId, maHd, tenHd, HinhThucBaoVe.TrucTiep, null, [
                new(ctHd.GiangVienId!.Value, ChucDanhHoiDong.ChuTich),
                new(tkHd.GiangVienId!.Value, ChucDanhHoiDong.ThuKy),
                new(uvHd.GiangVienId!.Value, ChucDanhHoiDong.UyVien),
            ]), ct));
        hd = await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IHoiDongService>().GhiNhanQuyetDinhAsync(
            hd.Id, new GhiNhanQuyetDinhHoiDongRequest(soQd, ngayKy, null, "Trưởng phòng Đào tạo"), ct));

        var suats = hoSoIds.Select((id, i) => new SuatLichRequest(
            hd.Id, id, phongId, ngayBv.AddDays(i / 16), (byte)(1 + (i % 16) / 4), i % 4 + 1)).ToList();
        var lichs = await _dong.ChayAsync(_giaoVu, _coSoId, sp => sp.GetRequiredService<ILichBaoVeService>().LuuAsync(dotId, new LuuLichBaoVeRequest(suats), ct));
        var lichMap = lichs.Where(x => x.HoiDongId == hd.Id).ToDictionary(x => x.SVTrongDotId, x => x.Id);

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IMoPhienService>().MoPhienAsync(hd.Id,
            new MoPhienRequest(hd.ThanhViens.Select(tv => new ThamDuRequest(tv.Id, true)).ToList()), ct));

        NguoiThucHien[] members = [ctHd, tkHd, uvHd];
        foreach (var id in hoSoIds)
        {
            var lichId = lichMap[id];
            for (var p = 0; p < members.Length; p++)
            {
                var diem = diemFunc(id, p);
                await _dong.ChayAsync(members[p], _coSoId, sp => sp.GetRequiredService<IChamDiemService>().LuuPhieuAsync(
                    lichId, new LuuPhieuDiemRequest(diem, "Bảo vệ tốt."), ct));
                await _dong.ChayAsync(members[p], _coSoId, sp => sp.GetRequiredService<IChamDiemService>().NopPhieuAsync(lichId, ct));
            }
            await _dong.ChayAsync(tkHd, _coSoId, sp => sp.GetRequiredService<IBienBanService>().LapAsync(
                lichId, new LapBienBanRequest($"Biên bản bảo vệ tại {maHd}."), ct));
        }

        await _dong.ChayAsync(_pdt, _coSoId, sp => sp.GetRequiredService<IChotDiemService>().ChotAsync(hd.Id, ct));
        return hd.Id;
    }

    private async Task<NguoiThucHien> TaiKhoanGvTheoMaAsync(string maGV, CancellationToken ct)
    {
        var gvId = await db.GiangVien.Where(g => g.MaGV == maGV || g.MaGV == "CNTT-" + maGV).Select(g => g.Id).SingleAsync(ct);
        var tk = await db.TaiKhoan.Where(t => t.GiangVienId == gvId && t.LoaiTK == LoaiTaiKhoan.GV)
            .Select(t => new { t.Id, t.TenDangNhap, t.GiangVienId, t.SinhVienId }).SingleAsync(ct);
        return new NguoiThucHien(tk.Id, tk.TenDangNhap, tk.GiangVienId, tk.SinhVienId);
    }

    private async Task<NguoiThucHien> TaiKhoanAsync(string tenDangNhap, CancellationToken ct)
    {
        var tk = await db.TaiKhoan.Where(x => x.TenDangNhap == tenDangNhap)
            .Select(x => new { x.Id, x.TenDangNhap, x.GiangVienId, x.SinhVienId }).SingleAsync(ct);
        return new NguoiThucHien(tk.Id, tk.TenDangNhap, tk.GiangVienId, tk.SinhVienId);
    }

    private static string DichHocKy(string hocKy, int lui)
    {
        var p = hocKy.Split('.');
        return $"{int.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture) - lui}.{p[1]}";
    }
}
