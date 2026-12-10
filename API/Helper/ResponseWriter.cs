using Model;

namespace API.Helper;

public static class ResponseWriter
{
    public static Task WriteAsync(HttpContext ctx, int status, string message)
    {
        ctx.Response.StatusCode = status;
        return ctx.Response.WriteAsJsonAsync(ResponseModel.Fail(message, null, ctx.TraceIdentifier));
    }
}
