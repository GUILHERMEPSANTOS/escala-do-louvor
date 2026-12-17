namespace EscalaDoLouvor.Domain.Common;

/// <summary>
/// Resultado de uma operação de negócio: sucesso ou falha com
/// <see cref="Error"/>. Fluxos de negócio esperados (validação, não
/// encontrado, conflito) usam Result em vez de exceções.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error? Error { get; }

    public static Result Success() => new(true, null);

    public static Result Failure(Error error) => new(false, error);

    public static Result<T> Success<T>(T value) => new(value, true, null);

    public static Result<T> Failure<T>(Error error) => new(default, false, error);
}

/// <summary>Resultado com valor em caso de sucesso.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? value, bool isSuccess, Error? error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    /// <summary>Valor do sucesso. Só pode ser acessado quando <see cref="Result.IsSuccess"/>.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException(
            "Não é possível acessar o valor de um resultado com falha.");
}
