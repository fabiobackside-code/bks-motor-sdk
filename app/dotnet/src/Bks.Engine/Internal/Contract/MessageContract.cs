using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Contract;

/// <summary>O contrato da mensagem de entrada: batimento memoizado por código, versão e tipo, e validação da instância.</summary>
internal sealed class MessageContract(IContractMatcher matcher, SchemaReader reader)
{
    private readonly ConcurrentDictionary<(string Code, int Version, Type Body), IReadOnlyList<BksError>> _matches = new();

    /// <summary>Os erros do contrato da mensagem; vazio quando ela passa.</summary>
    public IReadOnlyList<BksError> Check(CatalogEntry row, BksActionMessage message)
    {
        var bodyType = message.Body.GetType();
        var matched = _matches.GetOrAdd((row.TransactionCode, row.Version, bodyType), _ => matcher.Match(row.InputSchema, bodyType));
        return matched.Count > 0 ? matched : Validate(row.InputSchema, message);
    }

    /// <summary>A saída da <c>spt</c> contra o <c>output_schema</c>: um <c>50107</c> com as violações, ou vazio.</summary>
    public IReadOnlyList<BksError> CheckOutput(CatalogEntry row, string payloadOut)
    {
        var schema = reader.Read(row.OutputSchema);
        if (schema is null)
        {
            return [ContractErrors.UnreadableSchema()];
        }

        var violations = schema.Validate(payloadOut);
        return violations.Count == 0
            ? []
            : [ContractErrors.OutputViolation(string.Join(", ", violations.Select(violation => $"{violation.Path} {violation.Kind}")))];
    }

    private IReadOnlyList<BksError> Validate(string inputSchema, BksActionMessage message)
    {
        var schema = reader.Read(inputSchema);
        if (schema is null)
        {
            return [ContractErrors.UnreadableSchema()];
        }

        return schema.Validate(message.ToJson())
            .Select(violation => ContractErrors.PayloadViolation($"{violation.Path} {violation.Kind}"))
            .ToList();
    }
}
