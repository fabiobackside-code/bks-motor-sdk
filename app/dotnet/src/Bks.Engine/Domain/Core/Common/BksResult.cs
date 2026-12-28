using System;
using System.Collections.Generic;

namespace Bks.Engine;

/// <summary>Sucesso com valor, ou falha com ao menos um erro.</summary>
public sealed class BksResult<T>
{
    private BksResult(T? value, IReadOnlyList<BksError> errors) => (Value, Errors) = (value, errors);

    /// <summary>Verdadeiro quando não há erro.</summary>
    public bool IsSuccess => Errors.Count == 0;

    /// <summary>O valor, só no sucesso.</summary>
    public T? Value { get; }

    /// <summary>Os erros; vazia no sucesso.</summary>
    public IReadOnlyList<BksError> Errors { get; }

    /// <summary>Cria o sucesso.</summary>
    public static BksResult<T> Success(T value) => new(value, []);

    /// <summary>Cria a falha.</summary>
    public static BksResult<T> Failure(params IReadOnlyList<BksError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        return errors.Count > 0 ? new(default, errors) : throw new ArgumentException("A falha precisa de ao menos um erro.", nameof(errors));
    }
}
