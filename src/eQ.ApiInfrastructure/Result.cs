namespace eQ.ApiInfrastructure;

/// <summary>Represents the success or failure of an operation without a value.</summary>
public sealed class Result
{
    private Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool IsSuccess { get; }
    /// <summary>Gets whether the operation failed.</summary>
    public bool IsFailure => !IsSuccess;
    /// <summary>Gets the failure, when present.</summary>
    public Error? Error { get; }

    /// <summary>Creates a successful result.</summary>
    public static Result Success() => new(true, null);
    /// <summary>Creates a failed result.</summary>
    public static Result Failure(Error error) => new(false, error ?? throw new ArgumentNullException(nameof(error)));

    /// <summary>Runs an action when successful.</summary>
    public Result Tap(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsSuccess) action();
        return this;
    }

    /// <summary>Projects a successful result into a value-bearing result.</summary>
    public Result<T> Map<T>(Func<T> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? Result<T>.Success(map()) : Result<T>.Failure(Error!);
    }

    /// <summary>Chains another result-returning operation.</summary>
    public Result Bind(Func<Result> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        return IsSuccess ? bind() : this;
    }

    /// <summary>Turns a successful result into a failure when a predicate is false.</summary>
    public Result Ensure(Func<bool> predicate, Error error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);
        return IsSuccess && !predicate() ? Failure(error) : this;
    }

    /// <summary>Asynchronously projects a successful result into a value-bearing result.</summary>
    public async ValueTask<Result<T>> MapAsync<T>(Func<CancellationToken, ValueTask<T>> map, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? Result<T>.Success(await map(cancellationToken)) : Result<T>.Failure(Error!);
    }

    /// <summary>Asynchronously chains another result-returning operation.</summary>
    public async ValueTask<Result> BindAsync(Func<CancellationToken, ValueTask<Result>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        return IsSuccess ? await bind(cancellationToken) : this;
    }

    /// <summary>Projects the result into a value.</summary>
    public T Match<T>(Func<T> onSuccess, Func<Error, T> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess() : onFailure(Error!);
    }
}

/// <summary>Represents the success or failure of an operation with a value.</summary>
/// <typeparam name="T">The successful value type.</typeparam>
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T value)
    {
        _value = value ?? throw new ArgumentNullException(nameof(value));
        IsSuccess = true;
    }

    private Result(Error error)
    {
        Error = error ?? throw new ArgumentNullException(nameof(error));
        IsSuccess = false;
    }

    /// <summary>Gets whether the operation succeeded.</summary>
    public bool IsSuccess { get; }
    /// <summary>Gets whether the operation failed.</summary>
    public bool IsFailure => !IsSuccess;
    /// <summary>Gets the failure, when present.</summary>
    public Error? Error { get; }
    /// <summary>Gets the successful value.</summary>
    /// <exception cref="InvalidOperationException">The result is a failure.</exception>
    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("A failed result has no value.");

    /// <summary>Creates a successful result.</summary>
    public static Result<T> Success(T value) => new(value);
    /// <summary>Creates a failed result.</summary>
    public static Result<T> Failure(Error error) => new(error);

    /// <summary>Projects the successful value.</summary>
    public Result<TOut> Map<TOut>(Func<T, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? Result<TOut>.Success(map(Value)) : Result<TOut>.Failure(Error!);
    }

    /// <summary>Asynchronously projects the successful value.</summary>
    public async ValueTask<Result<TOut>> MapAsync<TOut>(Func<T, CancellationToken, ValueTask<TOut>> map, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(map);
        return IsSuccess ? Result<TOut>.Success(await map(Value, cancellationToken)) : Result<TOut>.Failure(Error!);
    }

    /// <summary>Chains another result-returning operation.</summary>
    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> bind)
    {
        ArgumentNullException.ThrowIfNull(bind);
        return IsSuccess ? bind(Value) : Result<TOut>.Failure(Error!);
    }

    /// <summary>Asynchronously chains another result-returning operation.</summary>
    public async ValueTask<Result<TOut>> BindAsync<TOut>(Func<T, CancellationToken, ValueTask<Result<TOut>>> bind, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(bind);
        return IsSuccess ? await bind(Value, cancellationToken) : Result<TOut>.Failure(Error!);
    }

    /// <summary>Projects either state into a value.</summary>
    public TOut Match<TOut>(Func<T, TOut> onSuccess, Func<Error, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return IsSuccess ? onSuccess(Value) : onFailure(Error!);
    }

    /// <summary>Runs an action when successful.</summary>
    public Result<T> Tap(Action<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsSuccess) action(Value);
        return this;
    }

    /// <summary>Turns a successful result into a failure when a predicate is false.</summary>
    public Result<T> Ensure(Func<T, bool> predicate, Error error)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(error);
        return IsSuccess && !predicate(Value) ? Failure(error) : this;
    }

    /// <summary>Converts a non-null value to a successful result.</summary>
    public static implicit operator Result<T>(T value) => Success(value);
    /// <summary>Converts an error to a failed result.</summary>
    public static implicit operator Result<T>(Error error) => Failure(error);
}
