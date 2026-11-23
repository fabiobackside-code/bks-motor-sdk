namespace Bks.Engine.Tests.Architecture.Samples;

/// <summary>Type whose surface the approved-surface guard compares with a sample list.</summary>
public static class BksSampleApproved
{
    /// <summary>The only member.</summary>
    public static string Describe(int count) => count.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Enum whose surface is the type and its value, without the runtime field.</summary>
public enum BksSampleApprovedKind
{
    /// <summary>The only value.</summary>
    Only = 0,
}

/// <summary>Delegate whose surface is the type alone, without the members the runtime implements.</summary>
public delegate int BksSampleApprovedCall(int count);
