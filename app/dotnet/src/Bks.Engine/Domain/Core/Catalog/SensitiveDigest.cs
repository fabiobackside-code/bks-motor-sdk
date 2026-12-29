using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Core.Catalog;

/// <summary>O HMAC-SHA256 dos campos sensíveis da entrada, com a chave do tenant e preso à transação. O valor do campo nunca sai daqui.</summary>
internal static class SensitiveDigest
{
    /// <summary>Nulo quando o layout não tem campo sensível.</summary>
    public static string? Compute(Layout layout, string json, BksSecret key, BksTransactionContext transaction) => Compute(
        layout, json, key,
        [transaction.TenantId, transaction.Channel, transaction.IdempotencyKey ?? string.Empty, transaction.UserId, Text(transaction.TransactionCode)]);

    /// <summary>O da decisão, preso ao número de autorização e à decisão; nulo quando o layout não tem campo sensível.</summary>
    public static string? Compute(Layout layout, string json, BksSecret key, BksTransactionContext transaction, PreparedDecision decision) => Compute(
        layout, json, key,
        [transaction.TenantId, Text(transaction.AuthorizationCode!.Value), decision.ToString(), transaction.UserId, Text(transaction.TransactionCode)]);

    private static string? Compute(Layout layout, string json, BksSecret key, string[] binding)
    {
        if (!layout.HasSensitive)
        {
            return null;
        }

        var builder = new StringBuilder();
        foreach (var part in binding)
        {
            Append(builder, part);
        }

        foreach (var (path, value) in layout.SensitiveValues(json))
        {
            Append(builder, path);
            Append(builder, value);
        }

        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key.Reveal()), Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexStringLower(hash);
    }

    private static string Text(long value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>O tamanho na frente impede que dois conjuntos de valores diferentes formem o mesmo texto.</summary>
    private static void Append(StringBuilder builder, string value) => builder.Append(value.Length).Append(':').Append(value);
}
