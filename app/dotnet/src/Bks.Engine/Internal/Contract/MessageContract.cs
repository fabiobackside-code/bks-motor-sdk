using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Contract;

/// <summary>O contrato da mensagem de entrada: batimento memoizado por código, versão e tipo, e validação da instância.</summary>
internal sealed class MessageContract(IContractMatcher matcher, SchemaReader reader)
{
    private readonly ConcurrentDictionary<(string Code, int Version, Type Body), IReadOnlyList<BksError>> _matches = new();

    /// <summary>Os erros do contrato da mensagem; vazio quando ela passa.</summary>
    public async Task<IReadOnlyList<BksError>> CheckAsync(CatalogEntry row, BksActionMessage message, CancellationToken ct)
    {
        var bodyType = message.Body.GetType();
        var key = (row.TransactionCode, row.Version, bodyType);
        if (!_matches.TryGetValue(key, out var matched))
        {
            matched = _matches.GetOrAdd(key, await matcher.MatchAsync(row.InputSchema, bodyType, ct).ConfigureAwait(false));
        }

        return matched.Count > 0 ? matched : await ValidateAsync(row.InputSchema, message, ct).ConfigureAwait(false);
    }

    /// <summary>A saída da <c>spt</c> contra o <c>output_schema</c>: um <c>50107</c> com as violações, ou vazio.</summary>
    public async Task<IReadOnlyList<BksError>> CheckOutputAsync(CatalogEntry row, string payloadOut, CancellationToken ct)
    {
        var schema = await reader.ReadAsync(row.OutputSchema, ct).ConfigureAwait(false);
        if (schema is null)
        {
            return [ContractErrors.UnreadableSchema()];
        }

        var violations = schema.Validate(payloadOut);
        return violations.Count == 0
            ? []
            : [ContractErrors.OutputViolation(string.Join(", ", violations.Select(violation => $"{violation.Path} {violation.Kind}")))];
    }

    private async Task<IReadOnlyList<BksError>> ValidateAsync(string inputSchema, BksActionMessage message, CancellationToken ct)
    {
        var schema = await reader.ReadAsync(inputSchema, ct).ConfigureAwait(false);
        if (schema is null)
        {
            return [ContractErrors.UnreadableSchema()];
        }

        return schema.Validate(message.ToJson())
            .Select(violation => ContractErrors.PayloadViolation($"{violation.Path} {violation.Kind}"))
            .ToList();
    }
}
