using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Upm.Infrastructure.TienDo;

namespace Upm.Api.Errors;

/// <summary>
/// Chặn sớm yêu cầu có <c>Content-Length</c> vượt giới hạn truyền tải (Phần 15.4): trả 413 ProblemDetails tiếng Việt
/// trước khi đọc thân yêu cầu. nginx và Kestrel cũng chặn ở tầng của chúng; lớp này bảo đảm phản hồi do API viết, không do proxy.
/// </summary>
internal sealed class GioiHanTepMiddleware(RequestDelegate next, IOptions<TepOptions> tepOptions, IProblemDetailsService problems)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var tranByte = Upm.Application.Files.GioiHanTaiLen.TranByte(tepOptions.Value.GioiHanToiDaMB);
        if (context.Request.ContentLength is { } dai && dai > tranByte)
        {
            var problem = GioiHanTepProblem.VuotTran(tepOptions.Value.GioiHanToiDaMB);
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
            return;
        }
        await next(context);
    }
}
