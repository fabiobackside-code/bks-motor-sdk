using System;
using System.Text.Json;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A resposta da chamada anterior, montada do que a chave guardou.</summary>
internal static class KeyReplay
{
    /// <summary>O sucesso desserializado no <c>TOut</c>, ou o erro gravado, com o <c>TransactionId</c> da chave.</summary>
    public static BksResult<TOut> Of<TOut>(KeyOutcome found)
    {
        var result = found.Error is null ? ValueOf<TOut>(found.RawData) : BksResult<TOut>.Failure(ErrorOf(found.Error));
        return result with { TransactionId = found.TransactionId };
    }

    /// <summary>O sucesso, a partir do texto JSON dos dados brutos.</summary>
    public static BksResult<TOut> ValueOf<TOut>(string? rawData)
    {
        try
        {
            return BksResult<TOut>.Success(string.IsNullOrWhiteSpace(rawData) ? default! : JsonSerializer.Deserialize<TOut>(rawData, EngineJson.Web)!);
        }
        catch (JsonException)
        {
            return BksResult<TOut>.Failure(TransactionErrors.ReplyOutOfContract("dados brutos da chave fora do tipo da saída"));
        }
    }

    /// <summary>O erro gravado, com a origem gravada; sem ela, <c>Engine</c>.</summary>
    public static BksError ErrorOf(string error)
    {
        try
        {
            var recorded = JsonSerializer.Deserialize<RecordedError>(error, EngineJson.Web);
            return recorded is { Message: not null } && Enum.TryParse<BksErrorType>(recorded.Type, out var type) && Enum.IsDefined(type)
                ? BksError.Declared(type, OriginOf(recorded.Origin), recorded.Code, recorded.Message, recorded.Source)
                : TransactionErrors.ReplyOutOfContract("erro da chave ilegível");
        }
        catch (JsonException)
        {
            return TransactionErrors.ReplyOutOfContract("erro da chave ilegível");
        }
    }

    private static BksErrorOrigin OriginOf(string? origin) =>
        Enum.TryParse<BksErrorOrigin>(origin, out var parsed) && Enum.IsDefined(parsed) ? parsed : BksErrorOrigin.Engine;

    private sealed record RecordedError(string? Type, int Code, string? Message, string? Source, string? Origin);
}
