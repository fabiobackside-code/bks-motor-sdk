using System;
using System.Collections.Generic;

namespace Bks.Engine;

/// <summary>Como o motor conversa com uma procedure. Herde para usar procedures que já têm outra assinatura.</summary>
public abstract class BksTransactionContract
{
    /// <summary>O nome que a linha do catálogo usa para escolher este contrato.</summary>
    public abstract string Name { get; }

    /// <summary>Os parâmetros da chamada, incluindo os de saída.</summary>
    public abstract IReadOnlyList<BksProcedureParameter> Write(BksProcedureRequest request);

    /// <summary>A resposta, a partir dos parâmetros de saída pelo nome, sem distinguir maiúsculas.</summary>
    public abstract BksProcedureReply Read(IReadOnlyDictionary<string, object?> outputs);
}

/// <summary>O que o motor sabe da chamada: o contexto da transação, com a fase, e a entrada.</summary>
public sealed record BksProcedureRequest(BksTransactionContext Context, BksPayload Payload);

/// <summary>Os tipos que um parâmetro de procedure aceita.</summary>
public enum BksParameterType
{
    /// <summary><c>text</c>, <c>varchar</c> ou <c>char</c>.</summary>
    Text,

    /// <summary><c>smallint</c>.</summary>
    SmallInt,

    /// <summary><c>integer</c>.</summary>
    Integer,

    /// <summary><c>bigint</c>.</summary>
    BigInt,

    /// <summary><c>numeric</c>.</summary>
    Decimal,

    /// <summary><c>boolean</c>.</summary>
    Boolean,

    /// <summary><c>date</c>.</summary>
    Date,

    /// <summary><c>timestamp</c>, sem fuso.</summary>
    Timestamp,

    /// <summary><c>timestamptz</c>, com fuso.</summary>
    TimestampWithZone,

    /// <summary><c>uuid</c>.</summary>
    Uuid,

    /// <summary><c>jsonb</c>, com o valor em texto.</summary>
    Json,
}

/// <summary>Um parâmetro pelo nome. O de saída entra com valor nulo.</summary>
public sealed record BksProcedureParameter(string Name, BksParameterType Type, object? Value = null);

/// <summary>A saída da procedure ou a recusa de negócio.</summary>
public sealed record BksProcedureReply
{
    private BksProcedureReply(BksPayload? output, BksError? refusal) => (Output, Refusal) = (output, refusal);

    /// <summary>A saída, só no sucesso.</summary>
    public BksPayload? Output { get; }

    /// <summary>A recusa de negócio; nula no sucesso.</summary>
    public BksError? Refusal { get; }

    /// <summary>Cria o sucesso.</summary>
    public static BksProcedureReply Success(BksPayload output)
    {
        ArgumentNullException.ThrowIfNull(output);
        return new(output, null);
    }

    /// <summary>Cria a recusa de negócio, com código de 61000 a 69999; desfaz a procedure e fica no log.</summary>
    public static BksProcedureReply Refused(int code, string tag, string description, string? field = null) =>
        new(null, new(code, tag, BksErrorKind.Business, description, field));

    internal static BksProcedureReply Refused(BksError refusal) => new(null, refusal);
}
