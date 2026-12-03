using System;
using System.Collections.Generic;

namespace Bks.Engine.Sessions.Results;

/// <summary>Resultado com o valor, em caso de sucesso, ou a coleção de erros.</summary>
public sealed record BksResult<T>
{
    private BksResult(T? value, IReadOnlyList<BksError> errors)
    {
        Value = value;
        Errors = errors;
    }

    /// <summary>Verdadeiro quando não há erro.</summary>
    public bool IsSuccess => Errors.Count == 0;

    /// <summary>O valor do sucesso; padrão na falha.</summary>
    public T? Value { get; }

    /// <summary>Os erros da falha, o técnico antes do reportável; vazia no sucesso.</summary>
    public IReadOnlyList<BksError> Errors { get; }

    /// <summary>O primeiro erro da falha; nulo no sucesso.</summary>
    public BksError? Error => IsSuccess ? null : Errors[0];

    /// <summary>O id que o <c>Execute</c> gerou no código com log, também na falha compensada; nulo sem log ou antes do <c>Execute</c>.</summary>
    public long? TransactionSeqLogId { get; init; }

    /// <summary>Sucesso com o valor.</summary>
    public static BksResult<T> Success(T value) => new(value, []);

    /// <summary>Falha com um erro.</summary>
    public static BksResult<T> Failure(BksError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new(default, [error]);
    }

    /// <summary>Falha com a coleção de erros, que não pode ser vazia.</summary>
    public static BksResult<T> Failure(IReadOnlyList<BksError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (errors.Count == 0)
        {
            throw new ArgumentException("A falha precisa de pelo menos um erro.", nameof(errors));
        }

        return new(default, [.. errors]);
    }
}
