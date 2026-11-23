using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Bks.Engine.Sessions.Transactions;
using Xunit;

namespace Bks.Engine.Tests.Sessions.Transactions;

public sealed class TransactionContextTests
{
    private const BindingFlags AllInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private static readonly string[] SptReturnFragments = ["Status", "Output", "PayloadOut", "Error", "TransactionId", "Rows"];

    [Fact]
    public void Context_HasNoSetterOtherThanInit()
    {
        var settable = typeof(BksTransactionContext).GetProperties(AllInstance)
            .Where(property => property.SetMethod is { } setter && !IsInit(setter))
            .Select(property => property.Name)
            .ToList();

        Assert.Empty(settable);
    }

    [Fact]
    public void Context_HasOnlyReadonlyFields()
    {
        var mutable = typeof(BksTransactionContext).GetFields(AllInstance)
            .Where(field => !field.IsInitOnly)
            .Select(field => field.Name)
            .ToList();

        Assert.Empty(mutable);
    }

    [Fact]
    public void Context_HasNoMemberForTheSptReturn()
    {
        var returned = typeof(BksTransactionContext).GetProperties(AllInstance)
            .Select(property => property.Name)
            .Where(name => SptReturnFragments.Any(fragment => name.Contains(fragment, StringComparison.Ordinal)))
            .ToList();

        Assert.Empty(returned);
    }

    private static bool IsInit(MethodInfo setter) =>
        setter.ReturnParameter.GetRequiredCustomModifiers().Contains(typeof(IsExternalInit));
}
