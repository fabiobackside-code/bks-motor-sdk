using System;
using System.Security.Cryptography;
using System.Text;

namespace Bks.Engine.Domain.Core.Catalog;

/// <summary>O HMAC-SHA256 dos campos sensíveis da entrada, com a chave do tenant. O valor do campo nunca sai daqui.</summary>
internal static class SensitiveDigest
{
    /// <summary>Nulo quando o layout não tem campo sensível.</summary>
    public static string? Compute(Layout layout, string json, BksSecret key)
    {
        if (!layout.HasSensitive)
        {
            return null;
        }

        var builder = new StringBuilder();
        foreach (var (path, value) in layout.SensitiveValues(json))
        {
            builder.Append(path).Append('=').Append(value).Append('\n');
        }

        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(key.Reveal()), Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexStringLower(hash);
    }
}
