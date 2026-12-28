using System;

namespace Bks.Engine;

/// <summary>Base opcional para quem prefere campos tipados sobre a linha do catálogo.</summary>
public abstract record BksTransaction<TResponse>;

/// <summary>O código do catálogo de um record tipado.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class BksCodeAttribute(string code) : Attribute
{
    /// <summary>O código no catálogo.</summary>
    public string Code { get; } = code;
}
