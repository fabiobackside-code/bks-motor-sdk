using System.Text.Json;
using Bks.Engine.Internal.Contract;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>O que o log gravou no <c>Execute</c>: a entrada e a saída, lidas na decisão.</summary>
public sealed class BksRecordedExecution
{
    private readonly string _input;
    private readonly string? _output;

    internal BksRecordedExecution(string input, string? output)
    {
        _input = input;
        _output = output;
    }

    /// <summary>Lê a entrada gravada no tipo pedido.</summary>
    public T? ReadInput<T>() => JsonSerializer.Deserialize<T>(_input, EngineJson.Web);

    /// <summary>Lê a saída gravada no tipo pedido; sem saída gravada, devolve o padrão do tipo.</summary>
    public T? ReadOutput<T>() => _output is null ? default : JsonSerializer.Deserialize<T>(_output, EngineJson.Web);
}
