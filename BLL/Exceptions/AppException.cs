namespace BLL.Exceptions;

/// <summary>Lỗi nghiệp vụ có mã HTTP; ExceptionMiddleware sẽ chuyển thành ResponseModel.</summary>
public class AppException : Exception
{
    public int StatusCode { get; }
    public AppException(int statusCode, string message) : base(message) => StatusCode = statusCode;

    public static AppException BadRequest(string m) => new(400, m);
    public static AppException Unauthorized(string m) => new(401, m);
    public static AppException Forbidden(string m) => new(403, m);
    public static AppException NotFound(string m) => new(404, m);
    public static AppException Conflict(string m) => new(409, m);
}
