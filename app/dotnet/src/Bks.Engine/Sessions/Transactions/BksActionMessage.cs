using System;
using System.Text.Json;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>A mensagem de uma action, que o motor serializa uma vez e leva à <c>spt</c> e ao log.</summary>
public sealed class BksActionMessage
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private string? _json;

    private BksActionMessage(object body) => Body = body;

    internal object Body { get; }

    /// <summary>Cria a mensagem com o objeto que a <c>spt</c> espera; recusa texto e o próprio envelope.</summary>
    /// <typeparam name="T">O tipo do corpo.</typeparam>
    public static BksActionMessage From<T>(T body)
        where T : notnull => Of(body);

    /// <summary>A mesma criação do <see cref="From{T}"/>, para quem tem o corpo sem restrição de tipo.</summary>
    internal static BksActionMessage Of(object body)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (body is string)
        {
            throw new ArgumentException("A mensagem precisa de um objeto, não de texto.", nameof(body));
        }

        if (IsEnvelope(body.GetType()))
        {
            throw new ArgumentException("A mensagem não pode ser o próprio envelope.", nameof(body));
        }

        return new BksActionMessage(body);
    }

    internal string ToJson() => _json ??= JsonSerializer.Serialize(Body, Body.GetType(), Web);

    private static bool IsEnvelope(Type type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(BksTransactionEnvelope<>))
            {
                return true;
            }
        }

        return false;
    }
}
