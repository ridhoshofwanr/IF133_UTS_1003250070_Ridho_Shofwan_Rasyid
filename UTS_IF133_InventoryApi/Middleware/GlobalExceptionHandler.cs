using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace UTS_IF133_InventoryApi.Middleware;

// Soal 3c: satu tempat untuk menangkap semua exception yang tidak tertangani.
// Detail lengkap (stack trace, pesan exception) hanya masuk log server;
// client hanya menerima ProblemDetails generik + traceId untuk dicocokkan dengan log.
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IProblemDetailsService problemDetails)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        logger.LogError(exception, "Unhandled exception pada {Method} {Path}. TraceId={TraceId}",
            context.Request.Method, context.Request.Path, context.TraceIdentifier);

        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "Terjadi kesalahan pada server",
                Detail = "Silakan coba lagi. Jika berulang, hubungi admin dengan menyertakan traceId."
            }
        });
    }
}
