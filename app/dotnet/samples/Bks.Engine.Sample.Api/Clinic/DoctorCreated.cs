using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>O médico cadastrado, pela transação que o gravou.</summary>
public sealed record DoctorCreated([property: JsonPropertyName("transaction_id")] long TransactionSeqLogId);
