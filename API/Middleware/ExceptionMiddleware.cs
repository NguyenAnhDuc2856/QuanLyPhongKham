using API.Helper;
using BLL.Exceptions;
using Microsoft.Data.SqlClient;

namespace API.Middleware;

/// <summary>Xử lý lỗi tập trung: mọi lỗi trả về ResponseModel thống nhất, lỗi hệ thống được ghi log kèm TraceId.</summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            var (status, message) = ex switch
            {
                AppException a => (a.StatusCode, a.Message),
                SqlException { Number: 2601 or 2627 } => (409, "Dữ liệu bị trùng với bản ghi đã tồn tại."),
                SqlException { Number: 547 } => (409, "Dữ liệu tham chiếu không hợp lệ hoặc đang được sử dụng."),
                _ => (500, "Đã xảy ra lỗi hệ thống. Vui lòng liên hệ quản trị viên kèm mã theo dõi.")
            };

            if (status >= 500) _logger.LogError(ex, "Lỗi không xử lý. TraceId={TraceId}", ctx.TraceIdentifier);
            else _logger.LogWarning("{Type}: {Message} (TraceId={TraceId})", ex.GetType().Name, ex.Message, ctx.TraceIdentifier);

            if (ctx.Response.HasStarted) throw;
            await ResponseWriter.WriteAsync(ctx, status, message);
        }
    }
}
