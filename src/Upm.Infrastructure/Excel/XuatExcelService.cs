using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Excel;
using Upm.Application.PhanQuyen;
using Upm.Application.TotNghiep;
using Upm.Domain.Common;
using Upm.Domain.Entities;
using Upm.Domain.Enums;
using Upm.Domain.Rules;
using Upm.Infrastructure.Persistence;

namespace Upm.Infrastructure.Excel;

/// <summary>
/// Xuất Excel (ClosedXML, MIT). Đợt và hồ sơ đều đi qua <see cref="IScopeFilter"/> (CLAUDE.md §5.7–5.8): ngoài phạm vi
/// thì coi như không tìm thấy. Điểm lấy bản ghi DiemDATN mới nhất của mỗi hồ sơ, lấy theo lô (không truy vấn từng SV).
/// Danh sách đẩy xét tốt nghiệp lấy từ <see cref="IXetTotNghiepService"/> để không có hai nguồn logic xét.
/// </summary>
public sealed class XuatExcelService(UpmDbContext db, IScopeFilter scope, IXetTotNghiepService xetTotNghiep) : IXuatExcelService
{
    private static readonly string[] TieuDe =
    [
        "STT", "MSSV", "Họ và tên", "Đề tài", "Điểm quá trình", "Điểm GVHD", "Điểm GVĐD", "Điểm bảo vệ",
        "Điểm ĐATN", "Điểm chữ", "Hệ 4", "Kết quả", "Chốt lúc",
    ];

    private static readonly string[] TieuDeTotNghiep =
    [
        "STT", "MSSV", "Họ và tên", "GPA", "GPA đạt (G02)", "Bản cuối (G01)", "Đủ điều kiện đẩy xét", "Lý do chưa đủ",
        "Xếp loại theo GPA", "Gợi ý xếp loại", "Căn cứ gợi ý", "Cảnh báo (G03)",
    ];

    public async Task<(byte[] Noi, string TenFile)> BangDiemDotAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await (await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct))
            .SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");

        var hoSos = await (await scope.LocAsync(db.SVTrongDot.AsNoTracking(), ct: ct))
            .Where(x => x.DotId == dotId)
            .OrderBy(x => x.SinhVien.MaSV)
            .Select(x => new { x.Id, x.SinhVien.MaSV, x.SinhVien.HoTen, DeTai = x.DeTai != null ? x.DeTai.TenDeTai : null })
            .ToListAsync(ct);
        var ids = hoSos.Select(x => x.Id).ToList();

        // Bản ghi điểm mới nhất của mỗi hồ sơ (một lần truy vấn, ghép bằng dictionary).
        var diem = (await db.DiemDATN.AsNoTracking()
            .Where(x => ids.Contains(x.SVTrongDotId))
            .OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.SVTrongDotId, x.DiemQuaTrinh, x.DiemGVHD, x.DiemGVDD, x.DiemBaoVe, x.DiemTong, x.DiemChu, x.DiemHe4, x.Dat, x.ChotLuc,
            })
            .ToListAsync(ct))
            .GroupBy(x => x.SVTrongDotId)
            .ToDictionary(g => g.Key, g => g.First());

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Bảng điểm");
        for (var c = 0; c < TieuDe.Length; c++) ws.Cell(1, c + 1).Value = TieuDe[c];
        ws.Row(1).Style.Font.Bold = true;

        var dong = 2;
        var stt = 1;
        foreach (var hs in hoSos)
        {
            ws.Cell(dong, 1).Value = stt++;
            ws.Cell(dong, 2).Value = hs.MaSV;
            ws.Cell(dong, 3).Value = hs.HoTen;
            ws.Cell(dong, 4).Value = hs.DeTai ?? string.Empty;
            if (diem.TryGetValue(hs.Id, out var d))
            {
                DatSo(ws.Cell(dong, 5), d.DiemQuaTrinh, "0.0");
                DatSo(ws.Cell(dong, 6), d.DiemGVHD, "0.0");
                DatSo(ws.Cell(dong, 7), d.DiemGVDD, "0.0");
                DatSo(ws.Cell(dong, 8), d.DiemBaoVe, "0.0");
                DatSo(ws.Cell(dong, 9), d.DiemTong, "0.0");
                ws.Cell(dong, 10).Value = d.DiemChu;
                DatSo(ws.Cell(dong, 11), d.DiemHe4, "0.00");
                ws.Cell(dong, 12).Value = d.Dat ? "Đạt" : "Không đạt";
                if (d.ChotLuc is { } chot) ws.Cell(dong, 13).Value = chot.ToString("dd/MM/yyyy HH:mm");
            }
            dong++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return (ms.ToArray(), $"bang-diem-{dot.MaDot}.xlsx");
    }

    public async Task<(byte[] Noi, string TenFile)> DanhSachXetTotNghiepAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await (await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct))
            .SingleOrDefaultAsync(x => x.Id == dotId, ct)
            ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");

        // Cùng nguồn với màn hình xét tốt nghiệp: đã kiểm phạm vi trong DanhSachAsync.
        var ds = await xetTotNghiep.DanhSachAsync(dotId, ct);
        return (DungBangXetTotNghiep(ds), $"xet-tot-nghiep-{dot.MaDot}.xlsx");
    }

    /// <summary>
    /// P2.1a: xuất danh sách của MỘT lượt đẩy xét (các SV trong lượt). Lượt phải thuộc đợt và trong phạm vi quyền.
    /// </summary>
    public async Task<(byte[] Noi, string TenFile)> DanhSachLuotXetTotNghiepAsync(long dotId, long luotId, CancellationToken ct = default)
    {
        var dot = await DotTrongPhamViAsync(dotId, ct);
        var luotTrongPhamVi = await (await scope.LocAsync(db.LuotDayXet.AsNoTracking(), ct: ct))
            .AnyAsync(x => x.Id == luotId && x.DotId == dotId, ct);
        if (!luotTrongPhamVi)
            throw new DomainException("UPM_DAY_XET_LUOT_NOT_FOUND", "Không tìm thấy lượt đẩy xét trong phạm vi được phép.");

        var svTrongLuot = await db.LuotDayXetSV.AsNoTracking().Where(x => x.LuotDayXetId == luotId)
            .Select(x => x.SVTrongDotId).ToListAsync(ct);
        var ds = (await xetTotNghiep.DanhSachAsync(dotId, ct)).Where(x => svTrongLuot.Contains(x.SVTrongDotId)).ToList();
        return (DungBangXetTotNghiep(ds), $"xet-tot-nghiep-{dot.MaDot}-luot-{luotId}.xlsx");
    }

    private static byte[] DungBangXetTotNghiep(IReadOnlyList<Upm.Application.TotNghiep.DuKienTotNghiepItem> ds)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Đẩy xét tốt nghiệp");
        for (var c = 0; c < TieuDeTotNghiep.Length; c++) ws.Cell(1, c + 1).Value = TieuDeTotNghiep[c];
        ws.Row(1).Style.Font.Bold = true;

        var dong = 2;
        var stt = 1;
        foreach (var m in ds)
        {
            ws.Cell(dong, 1).Value = stt++;
            ws.Cell(dong, 2).Value = m.MaSV;
            ws.Cell(dong, 3).Value = m.HoTen;
            DatSo(ws.Cell(dong, 4), m.Gpa, "0.00");
            ws.Cell(dong, 5).Value = m.GpaDat ? "Đạt" : "Chưa đạt";
            ws.Cell(dong, 6).Value = m.BanCuoiDaNop ? "Đã nộp" : "Chưa nộp";
            ws.Cell(dong, 7).Value = m.DuDieuKienDayXet ? "Có" : "Không";
            ws.Cell(dong, 8).Value = string.Join("; ", m.LyDo);
            ws.Cell(dong, 9).Value = TenXepLoai(m.XepLoai);
            ws.Cell(dong, 10).Value = TenXepLoai(m.XepLoaiGoiY);
            ws.Cell(dong, 11).Value = string.Join("; ", m.CanCuGoiY);
            ws.Cell(dong, 12).Value = string.Join("; ", m.CanhBao);
            dong++;
        }

        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }

    /// <summary>14.3: kết quả xét giao (lần xét gần nhất) kèm lý do và mã ngoại lệ, trong phạm vi quyền.</summary>
    public async Task<(byte[] Noi, string TenFile)> BaoCaoXetGiaoAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await DotTrongPhamViAsync(dotId, ct);
        var hoSos = await (await scope.LocAsync(db.SVTrongDot.AsNoTracking(), ct: ct))
            .Where(x => x.DotId == dotId)
            .OrderBy(x => x.SinhVien.MaSV)
            .Select(x => new { x.Id, x.SinhVien.MaSV, x.SinhVien.HoTen, x.TrangThai })
            .ToListAsync(ct);
        var ids = hoSos.Select(x => x.Id).ToList();
        var xetMoi = (await db.XetDieuKien.AsNoTracking()
            .Where(x => ids.Contains(x.SVTrongDotId) && (x.LoaiXet == LoaiXet.Giao || x.LoaiXet == LoaiXet.XetLai))
            .OrderByDescending(x => x.ThoiDiemXet).ThenByDescending(x => x.Id)
            .Select(x => new { x.SVTrongDotId, x.KetQua, x.MaNgoaiLe, x.LyDo, x.ThoiDiemXet })
            .ToListAsync(ct))
            .GroupBy(x => x.SVTrongDotId)
            .ToDictionary(g => g.Key, g => g.First());

        var dong = hoSos.Select((hs, i) =>
        {
            var xet = xetMoi.GetValueOrDefault(hs.Id);
            return new object?[] { i + 1, hs.MaSV, hs.HoTen, hs.TrangThai.ToString(), xet?.KetQua, xet?.MaNgoaiLe, xet?.LyDo, xet?.ThoiDiemXet };
        });
        return DungBang($"bao-cao-xet-giao-{dot.MaDot}.xlsx", "Xét giao",
            ["STT", "MSSV", "Họ và tên", "Trạng thái", "Kết quả xét", "Mã ngoại lệ", "Lý do", "Thời điểm xét"], dong);
    }

    /// <summary>14.3: phân công GVHD/GVĐD còn hiệu lực theo hồ sơ.</summary>
    public async Task<(byte[] Noi, string TenFile)> BaoCaoPhanCongAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await DotTrongPhamViAsync(dotId, ct);
        var pcs = await (await scope.LocAsync(db.PhanCong.AsNoTracking(), ct: ct))
            .Where(x => x.SVTrongDot.DotId == dotId && x.NgayKetThuc == null)
            .OrderBy(x => x.SVTrongDot.SinhVien.MaSV).ThenBy(x => x.VaiTro)
            .Select(x => new
            {
                x.SVTrongDot.SinhVien.MaSV,
                x.SVTrongDot.SinhVien.HoTen,
                DeTai = x.SVTrongDot.DeTai != null ? x.SVTrongDot.DeTai.TenDeTai : null,
                x.VaiTro,
                x.GiangVien.MaGV,
                GiangVien = x.GiangVien.HoTen,
                x.NgayBatDau,
            })
            .ToListAsync(ct);
        var dong = pcs.Select(x => new object?[] { x.MaSV, x.HoTen, x.DeTai, x.VaiTro.ToString(), x.MaGV, x.GiangVien, x.NgayBatDau });
        return DungBang($"bao-cao-phan-cong-{dot.MaDot}.xlsx", "Phân công",
            ["MSSV", "Họ và tên", "Đề tài", "Vai trò", "Mã GV", "Giảng viên", "Từ ngày"], dong);
    }

    /// <summary>14.3: lịch bảo vệ theo hội đồng (ngày, ca, thứ tự, phòng, trạng thái).</summary>
    public async Task<(byte[] Noi, string TenFile)> BaoCaoLichBaoVeAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await DotTrongPhamViAsync(dotId, ct);
        var lich = await (await scope.LocAsync(db.LichBaoVe.AsNoTracking(), ct: ct))
            .Where(x => x.HoiDong.DotId == dotId)
            .OrderBy(x => x.NgayBaoVe).ThenBy(x => x.Ca).ThenBy(x => x.ThuTu)
            .Select(x => new
            {
                x.HoiDong.MaHD,
                x.HoiDong.TenHD,
                x.NgayBaoVe,
                x.Ca,
                x.ThuTu,
                Phong = x.PhongBaoVe.TenPhong,
                x.SVTrongDot.SinhVien.MaSV,
                x.SVTrongDot.SinhVien.HoTen,
                x.TrangThai,
            })
            .ToListAsync(ct);
        var dong = lich.Select(x => new object?[] { x.MaHD, x.TenHD, x.NgayBaoVe, x.Ca, x.ThuTu, x.Phong, x.MaSV, x.HoTen, x.TrangThai.ToString() });
        return DungBang($"bao-cao-lich-bao-ve-{dot.MaDot}.xlsx", "Lịch bảo vệ",
            ["Mã HĐ", "Tên hội đồng", "Ngày bảo vệ", "Ca", "Thứ tự", "Phòng", "MSSV", "Họ và tên", "Trạng thái lịch"], dong);
    }

    /// <summary>14.3: danh sách hoãn bảo vệ, phải làm lại, không đủ điều kiện, kèm hạn hoãn.</summary>
    public async Task<(byte[] Noi, string TenFile)> BaoCaoHoanLamLaiAsync(long dotId, CancellationToken ct = default)
    {
        var dot = await DotTrongPhamViAsync(dotId, ct);
        TrangThaiSVTrongDot[] canXem =
        [
            TrangThaiSVTrongDot.HOAN_BAO_VE, TrangThaiSVTrongDot.PHAI_LAM_LAI,
            TrangThaiSVTrongDot.KHONG_DU_DK, TrangThaiSVTrongDot.KHONG_DU_DK_CHUYEN_THAY_THE,
        ];
        var hoSos = await (await scope.LocAsync(db.SVTrongDot.AsNoTracking(), ct: ct))
            .Where(x => x.DotId == dotId && canXem.Contains(x.TrangThai))
            .OrderBy(x => x.NgayHanHoanBaoVe).ThenBy(x => x.SinhVien.MaSV)
            .Select(x => new { x.SinhVien.MaSV, x.SinhVien.HoTen, x.TrangThai, x.LanLamLai, x.NgayHanHoanBaoVe })
            .ToListAsync(ct);
        var dong = hoSos.Select(x => new object?[] { x.MaSV, x.HoTen, x.TrangThai.ToString(), x.LanLamLai, x.NgayHanHoanBaoVe });
        return DungBang($"bao-cao-hoan-lam-lai-{dot.MaDot}.xlsx", "Hoãn - làm lại",
            ["MSSV", "Họ và tên", "Trạng thái", "Lần làm lại", "Hạn hoãn bảo vệ"], dong);
    }

    private async Task<DotDATN> DotTrongPhamViAsync(long dotId, CancellationToken ct) =>
        await (await scope.LocAsync(db.DotDATN.AsNoTracking(), ct: ct)).SingleOrDefaultAsync(x => x.Id == dotId, ct)
        ?? throw new DomainException("UPM_DOT_NOT_FOUND", "Không tìm thấy đợt trong phạm vi được phép.");

    /// <summary>Dựng một sheet: dòng 1 là tiêu đề (in đậm, cố định), các dòng sau là dữ liệu.</summary>
    private static (byte[] Noi, string TenFile) DungBang(string tenFile, string tenSheet, string[] tieuDe, IEnumerable<object?[]> dong)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add(tenSheet);
        for (var c = 0; c < tieuDe.Length; c++) ws.Cell(1, c + 1).Value = tieuDe[c];
        ws.Row(1).Style.Font.Bold = true;
        var r = 2;
        foreach (var d in dong)
        {
            for (var c = 0; c < d.Length; c++) GhiO(ws.Cell(r, c + 1), d[c]);
            r++;
        }
        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return (ms.ToArray(), tenFile);
    }

    private static void GhiO(IXLCell o, object? v)
    {
        switch (v)
        {
            case null: o.Value = string.Empty; break;
            case string s: o.Value = s; break;
            case DateTime dt: o.Value = dt; o.Style.DateFormat.Format = "dd/MM/yyyy HH:mm"; break;
            case DateOnly d: o.Value = d.ToDateTime(TimeOnly.MinValue); o.Style.DateFormat.Format = "dd/MM/yyyy"; break;
            case decimal m: o.Value = m; o.Style.NumberFormat.Format = "0.00"; break;
            case int i: o.Value = i; break;
            case long l: o.Value = l; break;
            case bool b: o.Value = b ? "Có" : "Không"; break;
            default: o.Value = v.ToString() ?? string.Empty; break;
        }
    }

    private static string TenXepLoai(XepLoaiTotNghiep xepLoai) => xepLoai switch
    {
        XepLoaiTotNghiep.XuatSac => "Xuất sắc",
        XepLoaiTotNghiep.Gioi => "Giỏi",
        XepLoaiTotNghiep.Kha => "Khá",
        _ => "Trung bình",
    };

    private static void DatSo(IXLCell cell, decimal so, string dinhDang)
    {
        cell.Value = so;
        cell.Style.NumberFormat.Format = dinhDang;
    }
}
