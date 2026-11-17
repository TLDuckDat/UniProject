using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Upm.Application.Excel;
using Upm.Application.PhanQuyen;
using Upm.Application.TotNghiep;
using Upm.Domain.Common;
using Upm.Domain.Entities;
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
        return (ms.ToArray(), $"xet-tot-nghiep-{dot.MaDot}.xlsx");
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
