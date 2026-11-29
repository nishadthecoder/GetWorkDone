namespace GetWorkDone.Domain.SharedKernel;

/// <summary>
/// Outcome of an operation that can fail for expected, non-exceptional reasons.
/// Exceptions are reserved for programmer errors and infrastructure faults.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, DomainError error)
    {
        if (isSuccess && error != DomainError.None)
            throw new InvalidOperationException("A successful result cannot carry an error.");

        if (!isSuccess && error == DomainError.None)
            throw new InvalidOperationException("A failed result must carry an error.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public DomainError Error { get; }

    public static Result Success() => new(true, DomainError.None);

    public static Result Failure(DomainError error) => new(false, error);

    public static Result<TValue> Success<TValue>(TValue value) => new(value, true, DomainError.None);

    public static Result<TValue> Failure<TValue>(DomainError error) => new(default, false, error);

    public static Result<TValue> Create<TValue>(TValue? value) =>
        value is not null ? Success(value) : Failure<TValue>(DomainError.NullValue);
}

/// <summary>Result carrying a value on success.</summary>
public sealed class Result<TValue> : Result
{
    private readonly TValue? _value;

    internal Result(TValue? value, bool isSuccess, DomainError error) : base(isSuccess, error) => _value = value;

    /// <summary>
    /// The success value. Throws when the result is a failure — callers must
    /// check <see cref="Result.IsSuccess"/> first.
    /// </summary>
    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    public static implicit operator Result<TValue>(TValue value) => Success(value);
}

/// <summary>
/// A failure reason. <see cref="Code"/> is a stable, machine-readable string
/// safe to expose to clients; <see cref="Message"/> is human-readable and must
/// never contain secrets, tokens or personal data.
/// </summary>
public sealed record DomainError(string Code, string Message, ErrorType Type = ErrorType.Failure)
{
    public static readonly DomainError None = new(string.Empty, string.Empty, ErrorType.Failure);

    public static readonly DomainError NullValue = new(
        "Error.NullValue",
        "A null value was provided.",
        ErrorType.Validation);

    public static DomainError Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static DomainError NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static DomainError Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static DomainError Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static DomainError Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);

    public static DomainError Failure(string code, string message) => new(code, message, ErrorType.Failure);
}

public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    Unauthorized = 4,
    Forbidden = 5,
}
