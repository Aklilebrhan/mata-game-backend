namespace Mata.Shared;

public enum ErrorType
{
    Validation = 0,
    NotFound = 1,
    Conflict = 2,
    Unauthorized = 3,
    Forbidden = 4,
    RateLimited = 5,
    Failure = 6
}

public sealed record AppError(string Code, string Message, ErrorType Type)
{
    public static AppError Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static AppError NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static AppError Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static AppError Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
    public static AppError Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
    public static AppError RateLimited(string code, string message) => new(code, message, ErrorType.RateLimited);
    public static AppError Failure(string code, string message) => new(code, message, ErrorType.Failure);
}

public class Result
{
    protected Result(bool isSuccess, AppError? error)
    {
        if (isSuccess && error is not null)
            throw new InvalidOperationException("Successful result cannot contain an error.");
        if (!isSuccess && error is null)
            throw new InvalidOperationException("Failed result must contain an error.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public AppError? Error { get; }

    public static Result Success() => new(true, null);
    public static Result Failure(AppError error) => new(false, error);
    public static Result<T> Success<T>(T value) => new(value, true, null);
    public static Result<T> Failure<T>(AppError error) => new(default, false, error);
}

public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, bool isSuccess, AppError? error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot access Value on a failed result: {Error?.Code}");

    public static implicit operator Result<T>(AppError error) => Failure<T>(error);
    public static implicit operator Result<T>(T value) => Success(value);
}
