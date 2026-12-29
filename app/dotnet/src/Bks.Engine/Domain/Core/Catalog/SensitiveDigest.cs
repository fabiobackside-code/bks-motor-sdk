using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Bks.Engine.Domain.Core.Catalog;

/// <summary>O HMAC-SHA256 dos campos sensíveis da entrada, com a chave do tenant e preso à transação. O valor do campo nunca sai daqui.</summary>
internal static class SensitiveDigest
{
    /// <summary>Nulo quando o layout não tem campo sensível.</summary>
    public static string? Compute(Layout layout, string json, BksSecret key, BksTransactionContext transaction)
    {
        if (!layout.HasSensitive)
        {
            return null;
        }

        var builder = new StringBuilder();
        foreach (var part in new[] { transaction.TenantId, transaction.Channel, transaction.IdempotencyKey ?? string.Empty, transaction.UserId, transaction.TransactionCode.ToString(CultureInfo.InvariantCulture) })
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

    /// <summary>O tamanho na frente impede que dois conjuntos de valores diferentes formem o mesmo texto.</summary>
    private static void Append(StringBuilder builder, string value) => builder.Append(value.Length).Append(':').Append(value);
}
