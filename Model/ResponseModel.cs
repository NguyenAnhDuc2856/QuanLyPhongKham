namespace Model;

public class ResponseModel<T>
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public IDictionary<string, string[]>? Errors { get; set; }
    public string? TraceId { get; set; }
}

public static class ResponseModel
{
    public static ResponseModel<T> Ok<T>(T data, string? message = null)
        => new() { Success = true, Data = data, Message = message };

    public static ResponseModel<object> Fail(string message, IDictionary<string, string[]>? errors = null, string? traceId = null)
        => new() { Success = false, Message = message, Errors = errors, TraceId = traceId };
}
