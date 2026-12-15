namespace Bks.Engine.Tests.Architecture.Samples;

/// <summary>Tipo cuja superfície a guarda da superfície aprovada compara com uma lista de amostra.</summary>
public static class BksSampleApproved
{
    /// <summary>O único membro.</summary>
    public static string Describe(int count) => count.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Enum cuja superfície é o tipo e o valor, sem o campo do runtime.</summary>
public enum BksSampleApprovedKind
{
    /// <summary>O único valor.</summary>
    Only = 0,
}

/// <summary>Delegate cuja superfície é só o tipo, sem os membros que o runtime implementa.</summary>
public delegate int BksSampleApprovedCall(int count);
