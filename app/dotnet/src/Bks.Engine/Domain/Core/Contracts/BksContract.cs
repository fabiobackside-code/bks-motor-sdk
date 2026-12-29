using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace Bks.Engine.Domain.Core.Contracts;

/// <summary>O contrato do motor: pHeader, pPayload, pOutput e pError.</summary>
internal sealed class BksContract : BksTransactionContract
{
    public const string ContractName = "BKS";

    public override string Name => ContractName;

    public override IReadOnlyList<BksProcedureParameter> Write(BksProcedureRequest request) =>
    [
        new("pHeader", BksParameterType.Json, Header(request)),
        new("pPayload", BksParameterType.Json, request.Payload.Json),
        new("pOutput", BksParameterType.Json),
        new("pError", BksParameterType.Json),
    ];

    public override BksProcedureReply Read(IReadOnlyDictionary<string, object?> outputs)
    {
        // Sem os dois parâmetros, a saída vai vazia e o motor a recusa como inválida.
        if (!outputs.ContainsKey("pOutput") || !outputs.ContainsKey("pError"))
        {
            return BksProcedureReply.Success(BksPayload.Parse(string.Empty));
        }

        return Text(outputs, "pError") is { } refusal
            ? Refused(JsonNode.Parse(refusal))
            : BksProcedureReply.Success(BksPayload.Parse(Text(outputs, "pOutput") ?? "{}"));
    }

    private static string Header(BksProcedureRequest request) => ContextJson.Header(request.Context).ToJsonString();

    private static BksProcedureReply Refused(JsonNode? node) => BksProcedureReply.Refused(RefusalJson.FromProcedure(node));

    private static string? Text(IReadOnlyDictionary<string, object?> outputs, string name) =>
        outputs[name] is string text && text != "null" ? text : null;
}
