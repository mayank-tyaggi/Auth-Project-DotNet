namespace Auth.Common.Responses;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public string? Message { get; set; }
    public T? Data { get; set; }
    public IReadOnlyList<string>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, int statusCode = 200, string? message = null) => new()
    {
        Success = true,
        StatusCode = statusCode,
        Message = message,
        Data = data
    };

    public static ApiResponse<T> Fail(string message, int statusCode, IReadOnlyList<string>? errors = null) => new()
    {
        Success = false,
        StatusCode = statusCode,
        Message = message,
        Errors = errors
    };
}

public static class ApiResponse
{
    public static ApiResponse<object> Fail(string message, int statusCode, IReadOnlyList<string>? errors = null) =>
        ApiResponse<object>.Fail(message, statusCode, errors);
}
