using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>O aluno cadastrado, pela transação que o gravou.</summary>
public sealed record StudentCreated([property: JsonPropertyName("transaction_id")] long TransactionSeqLogId);
