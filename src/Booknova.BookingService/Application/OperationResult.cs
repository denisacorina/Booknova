namespace Booknova.BookingService.Application;

public enum OperationError
{
    Validation,
    NotFound,
    Forbidden,
    Conflict,
    Failure
}

public sealed record OperationResult<T>(T? Value, OperationError? Error, string? Message)
{
    public bool IsSuccess => Error is null;
    public static OperationResult<T> Success(T value) => new(value, null, null);
    public static OperationResult<T> Fail(OperationError error, string message) => new(default, error, message);
}

public sealed record OperationResult(OperationError? Error, string? Message)
{
    public bool IsSuccess => Error is null;
    public static OperationResult Success() => new(null, null);
    public static OperationResult Fail(OperationError error, string message) => new(error, message);
}
