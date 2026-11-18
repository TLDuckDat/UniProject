using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Upm.Application.Files;

namespace Upm.Api.Errors;

/// <summary>
/// Trả lỗi 413 tiếng Việt có mã nghiệp vụ khi tệp vượt giới hạn truyền tải (Phần 15.4). Dùng chung cho middleware,
/// exception handler và phản hồi ModelState, để mọi đường đi đều cho cùng một mã và cùng một thông điệp.
/// </summary>
internal static class GioiHanTepProblem
{
    /// <summary>Từ khóa trong thông điệp của FormOptions.MultipartBodyLengthLimit ("Multipart body length limit N exceeded.").</summary>
    private const string TuKhoaVuotForm = "length limit";

    public static ProblemDetails VuotTran(int gioiHanToiDaMB)
    {
        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status413PayloadTooLarge,
            Title = ProblemDetailsSetup.DefaultTitle(StatusCodes.Status413PayloadTooLarge),
            Detail = GioiHanTaiLen.ThongDiepVuotTran(GioiHanTaiLen.TranMB(gioiHanToiDaMB)),
        };
        problem.Extensions[ProblemDetailsSetup.CodeKey] = GioiHanTaiLen.MaVuotTranGioiHan;
        return problem;
    }

    /// <summary>Lỗi ModelState do form vượt trần (MVC bọc lỗi form thành lỗi kiểm dữ liệu 400).</summary>
    public static bool LaVuotTranTrongModelState(ModelStateDictionary modelState) =>
        modelState.Values.SelectMany(v => v.Errors)
            .Any(e => e.ErrorMessage.Contains(TuKhoaVuotForm, StringComparison.OrdinalIgnoreCase)
                || (e.Exception?.Message.Contains(TuKhoaVuotForm, StringComparison.OrdinalIgnoreCase) ?? false));
}
