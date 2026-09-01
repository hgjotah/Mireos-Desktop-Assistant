namespace DesktopAssistant.Shared;

/// <summary>
/// Represents the result of an operation that can succeed or fail.
/// Provides a monadic pattern for error handling without exceptions.
/// </summary>
public sealed class Result<T>
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public T? Value { get; }
    public string? Error { get; }
    public Exception? Exception { get; }

    private Result(T value)
    {
        IsSuccess = true;
        Value = value;
        Error = null;
        Exception = null;
    }

    private Result(string error, Exception? exception = null)
    {
        IsSuccess = false;
        Value = default;
        Error = error;
        Exception = exception;
    }

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(string error) => new(error);
    public static Result<T> Failure(string error, Exception? exception) => new(error, exception);

    public Result<TOut> Map<TOut>(Func<T, TOut> mapper)
    {
        if (IsSuccess && Value is not null)
            return Result<TOut>.Success(mapper(Value));
        return Result<TOut>.Failure(Error ?? "Unknown error", Exception);
    }

    public async Task<Result<TOut>> MapAsync<TOut>(Func<T, Task<TOut>> mapper)
    {
        if (IsSuccess && Value is not null)
        {
            var result = await mapper(Value);
            return Result<TOut>.Success(result);
        }
        return Result<TOut>.Failure(Error ?? "Unknown error", Exception);
    }

    public T GetValueOrDefault(T defaultValue) => IsSuccess && Value is not null ? Value : defaultValue;

    public override string ToString() => IsSuccess ? $"Success({Value})" : $"Failure({Error})";
}

/// <summary>
/// Non-generic result for operations that don't return a value.
/// </summary>
public sealed class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public string? Error { get; }
    public Exception? Exception { get; }

    private Result(bool success, string? error = null, Exception? exception = null)
    {
        IsSuccess = success;
        Error = error;
        Exception = exception;
    }

    public static Result Success() => new(true);
    public static Result Failure(string error) => new(false, error);
    public static Result Failure(string error, Exception exception) => new(false, error, exception);

    public override string ToString() => IsSuccess ? "Success" : $"Failure({Error})";
}
