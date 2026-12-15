using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>O estado de uma transação como a API de exemplo o mostra: sem o cabeçalho nem o que o log gravou.</summary>
public sealed record TransactionStateView(
    [property: JsonPropertyName("transaction_id")] long? TransactionSeqLogId,
    [property: JsonPropertyName("transaction_code")] string TransactionCode,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("created_at")] DateTimeOffset CreatedAt,
    [property: JsonPropertyName("completed_at")] DateTimeOffset? CompletedAt,
    [property: JsonPropertyName("reversal_transaction_id")] long? ReversalTransactionId,
    [property: JsonPropertyName("reversal_of")] long? ReversalOf,
    [property: JsonPropertyName("allowed_actions")] IReadOnlyList<string> AllowedActions)
{
    /// <summary>A visão do estado que o motor apurou.</summary>
    public static TransactionStateView From(BksTransactionState state) =>
        new(state.TransactionSeqLogId, state.TransactionCode, state.Status.ToString(), state.CreatedAt, state.CompletedAt,
            state.ReversalTransactionId, state.ReversalOf, state.AllowedActions.Select(action => action.ToString()).ToArray());
}
