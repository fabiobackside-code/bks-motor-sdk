using Bks.Engine.Sessions;
using Microsoft.AspNetCore.Http;

namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>Monta o cabeçalho da sessão a partir dos cabeçalhos HTTP do exemplo.</summary>
public static class RequestHeaders
{
    /// <summary>O cabeçalho da sessão com <c>X-Device-Id</c>, <c>X-User-Id</c>, <c>X-Approver-Id</c> e o canal do grupo.</summary>
    public static BksRequestHeader ToHeader(HttpRequest request, string channel) =>
        new(
            request.Headers["X-Device-Id"].ToString(),
            channel,
            Optional(request, "X-User-Id"),
            Optional(request, "X-Approver-Id"),
            credential: null,
            headers: null);

    /// <summary>O valor do cabeçalho, ou nulo quando ele falta ou vem vazio.</summary>
    internal static string? Optional(HttpRequest request, string name)
    {
        var value = request.Headers[name].ToString();
        return value.Length == 0 ? null : value;
    }
}
