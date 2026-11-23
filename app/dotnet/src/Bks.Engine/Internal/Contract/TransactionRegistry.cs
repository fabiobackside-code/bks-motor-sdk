using System;
using System.Collections.Generic;

namespace Bks.Engine.Internal.Contract;

/// <summary>Os códigos registrados na composição, consultados por código na execução.</summary>
internal sealed class TransactionRegistry
{
    private readonly Dictionary<string, ITransactionRegistration> _registrations = new(StringComparer.Ordinal);

    /// <summary>Acrescenta o registro; falso quando o código já existe.</summary>
    public bool TryAdd(ITransactionRegistration registration) => _registrations.TryAdd(registration.Code, registration);

    /// <summary>O registro do código, ou nulo sem registro.</summary>
    public ITransactionRegistration? Find(string code) => _registrations.GetValueOrDefault(code);
}
