namespace Frameworks.Api;

public sealed class ApiResponse
{
    public bool Success { get; init; }

    public int Code { get; init; }

    public string Message { get; init; } = string.Empty;

    public object? Data { get; init; }

    public object? Errors { get; init; }

    public string? TraceId { get; init; }

    public static ApiResponse Ok(object? data, int code, string? traceId)
    {
        return new ApiResponse
        {
            Success = true,
            Code = code,
            Message = "OK",
            Data = data,
            TraceId = traceId,
        };
    }

    public static ApiResponse Fail(int code, string message, string? traceId, object? errors = null, object? data = null)
    {
        return new ApiResponse
        {
            Success = false,
            Code = code,
            Message = message,
            Data = data,
            Errors = errors,
            TraceId = traceId,
        };
    }
}