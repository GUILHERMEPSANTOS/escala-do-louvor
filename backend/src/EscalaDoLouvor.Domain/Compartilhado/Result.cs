namespace EscalaDoLouvor.Domain.Common;

/// <summary>
/// Resultado de uma operação de negócio: sucesso ou falha com
/// <see cref="Error"/>. Fluxos de negócio esperados (validação, não
/// encontrado, conflito) usam Result em vez de exceções.
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error? erro)
    {
        IsSuccess = isSuccess;
        Error = erro;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public Error? Error { get; }

    public static Result Success() => new(true, null);

    public static Result Failure(Error erro) => new(false, erro);

    public static Result<T> Success<T>(T valor) => new(valor, true, null);

    public static Result<T> Failure<T>(Error erro) => new(default, false, erro);
}

/// <summary>Resultado com valor em caso de sucesso.</summary>
public sealed class Result<T> : Result
{
    private readonly T? _value;

    internal Result(T? valor, bool isSuccess, Error? erro)
        : base(isSuccess, erro)
    {
        _value = valor;
    }

    /// <summary>Valor do sucesso. Só pode ser acessado quando <see cref="Result.IsSuccess"/>.</summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException(
            "Não é possível acessar o valor de um resultado com falha.");
}
