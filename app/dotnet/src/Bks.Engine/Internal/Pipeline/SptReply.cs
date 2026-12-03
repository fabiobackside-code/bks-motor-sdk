using System;
using System.Text.Json;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>O retorno da <c>spt</c> como resultado: a saída no tipo da action, ou o erro que ela declarou.</summary>
internal static class SptReply
{
    public static BksResult<T> Translate<T>(BksAction action, CatalogEntry row, SptOutcome outcome)
    {
        if (outcome.Status != 0)
        {
            return ErrorOf(outcome.Error) is { } declared
                ? BksResult<T>.Failure(declared)
                : BksResult<T>.Failure(TransactionErrors.ReplyOutOfContract("p_error ilegível ou com type desconhecido"));
        }

        if (action == BksAction.Execute && row.WritesLog && outcome.TransactionSeqLogId <= 0)
        {
            return BksResult<T>.Failure(TransactionErrors.ReplyOutOfContract("Execute com log sem transaction_id"));
        }

        return ValueOf<T>(outcome.PayloadOut);
    }

    private static BksResult<T> ValueOf<T>(string? payloadOut)
    {
        if (string.IsNullOrWhiteSpace(payloadOut))
        {
            return BksResult<T>.Success(default!);
        }

        try
        {
            return BksResult<T>.Success(JsonSerializer.Deserialize<T>(payloadOut, EngineJson.Web)!);
        }
        catch (JsonException)
        {
            return BksResult<T>.Failure(TransactionErrors.ReplyOutOfContract("p_payload_out fora do tipo da action"));
        }
    }

    private static BksError? ErrorOf(string? error)
    {
        try
        {
            var declared = string.IsNullOrWhiteSpace(error) ? null : JsonSerializer.Deserialize<DeclaredError>(error, EngineJson.Web);
            return declared is { Message: not null } && Enum.TryParse<BksErrorType>(declared.Type, ignoreCase: false, out var type)
                && Enum.IsDefined(type)
                ? BksError.Declared(type, type == BksErrorType.Business ? BksErrorOrigin.SqlBusiness : BksErrorOrigin.SqlTransaction, declared.Code, declared.Message, declared.Source)
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record DeclaredError(string? Type, int Code, string? Message, string? Source);
}
