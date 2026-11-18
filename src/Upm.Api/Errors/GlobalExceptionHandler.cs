using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Upm.Application.Files;
using Upm.Application.XacThuc;
using Upm.Domain.Common;
using Upm.Infrastructure.TienDo;

namespace Upm.Api.Errors;

/// <summary>
/// Chuyển mọi exception chưa bắt thành ProblemDetails.
/// <see cref="DomainException"/> → 422 kèm <c>code</c> nghiệp vụ, hoặc 403 nếu là mã từ chối quyền (<see cref="DomainException.LaLoiTuChoiQuyen"/>); lỗi khác → 500 (không lộ chi tiết ra ngoài môi trường dev).
/// Tệp vượt giới hạn truyền tải (Kestrel/FormOptions) → 413 với mã <c>UPM_TEP_VUOT_TRAN_GIOI_HAN</c>, không trả trang HTML.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    IOptions<TepOptions> tepOptions,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ProblemDetails problem;

        switch (exception)
        {
            case TamKhoaDangNhapException khoa:
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = ProblemDetailsSetup.DefaultTitle(StatusCodes.Status429TooManyRequests),
                    Detail = khoa.Message,
                };
                problem.Extensions[ProblemDetailsSetup.CodeKey] = khoa.Code;
                httpContext.Response.Headers.RetryAfter =
                    ((int)Math.Ceiling(khoa.ThuLaiSau.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
                break;

            case XacThucException auth:
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = ProblemDetailsSetup.DefaultTitle(StatusCodes.Status401Unauthorized),
                    Detail = auth.Message,
                };
                problem.Extensions[ProblemDetailsSetup.CodeKey] = auth.Code;
                break;

            case DomainException domain:
                var status = DomainException.LaLoiTuChoiQuyen(domain.Code)
                    ? StatusCodes.Status403Forbidden
                    : StatusCodes.Status422UnprocessableEntity;
                logger.LogWarning("Vi phạm nghiệp vụ {Code} ({Status}): {Message}", domain.Code, status, domain.Message);
                problem = new ProblemDetails
                {
                    Status = status,
                    Title = ProblemDetailsSetup.DefaultTitle(status),
                    Detail = domain.Message,
                };
                problem.Extensions[ProblemDetailsSetup.CodeKey] = domain.Code;
                break;

            // Vượt giới hạn truyền tải: Kestrel (413) hoặc FormOptions.MultipartBodyLengthLimit. ASP.NET Core bọc lỗi form
            // thành BadHttpRequestException 400 với InvalidDataException bên trong, nên xét cả chuỗi exception lồng nhau.
            case { } when LaVuotTranTaiLen(exception):
                problem = TepVuotTranGioiHan();
                break;

            case BadHttpRequestException badRequest:
                problem = new ProblemDetails
                {
                    Status = badRequest.StatusCode,
                    Detail = environment.IsDevelopment() ? badRequest.Message : null,
                };
                break;

            default:
                logger.LogError(exception, "Lỗi chưa xử lý khi gọi {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Detail = environment.IsDevelopment() ? exception.Message : null,
                };
                break;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    /// <summary>Lỗi do vượt giới hạn truyền tải: 413 từ Kestrel, hoặc thông điệp "length limit" của form (kể cả lồng trong exception khác).</summary>
    private static bool LaVuotTranTaiLen(Exception exception)
    {
        if (exception is BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge }) return true;
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (e is InvalidDataException && e.Message.Contains("length limit", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    /// <summary>413 tiếng Việt có mã nghiệp vụ; con số MB là giới hạn truyền tải thật của máy chủ (trần + 10%).</summary>
    private ProblemDetails TepVuotTranGioiHan() => GioiHanTepProblem.VuotTran(tepOptions.Value.GioiHanToiDaMB);
}
