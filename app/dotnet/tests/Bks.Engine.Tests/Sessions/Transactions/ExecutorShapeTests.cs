using System;
using System.Linq;
using System.Reflection;
using Bks.Engine.Sessions.Transactions;
using Xunit;

namespace Bks.Engine.Tests.Sessions.Transactions;

public sealed class ExecutorShapeTests
{
    private const BindingFlags AllInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

    private static readonly Assembly Engine = typeof(BksExecutor<,>).Assembly;

    [Fact]
    public void Executor_HasNoPublicOrProtectedConstructor()
    {
        var visible = typeof(BksExecutor<,>).GetConstructors(AllInstance)
            .Where(ctor => ctor.IsPublic || ctor.IsFamily || ctor.IsFamilyOrAssembly)
            .ToList();

        Assert.Empty(visible);
    }

    [Fact]
    public void TransactionalExecutor_IsTheOnlyPublicTypeDerivedFromTheExecutor()
    {
        var derived = Engine.GetExportedTypes()
            .Where(type => type != typeof(BksExecutor<,>) && DerivesFromExecutor(type))
            .ToList();

        Assert.Equal([typeof(BksTransactionalExecutor<,,>)], derived);
    }

    [Fact]
    public void TransactionalExecutor_HasApplyRuleAsync_AsTheOnlyAbstractMember()
    {
        var abstractMembers = typeof(BksTransactionalExecutor<,,>).GetMethods(AllInstance)
            .Where(method => method.IsAbstract)
            .Select(method => method.Name)
            .ToList();

        Assert.Equal(["ApplyRuleAsync"], abstractMembers);
    }

    [Fact]
    public void Assembly_HasNoDirectExecutor()
    {
        var direct = Engine.GetTypes().Where(type => type.Name.StartsWith("BksDirectExecutor", StringComparison.Ordinal));

        Assert.Empty(direct);
    }

    [Fact]
    public void Action_HasNoRegisterValue()
    {
        var values = Enum.GetValues<BksAction>().Select(action => (int)action).ToList();

        Assert.Equal([1, 2, 4, 8], values);
    }

    private static bool DerivesFromExecutor(Type type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(BksExecutor<,>))
            {
                return true;
            }
        }

        return false;
    }
}
