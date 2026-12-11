using System;
using System.Linq;
using System.Reflection;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Extensibility;
using Xunit;

namespace Bks.Engine.Tests.PublicApi;

public sealed class PendingSurfaceTests
{
    private const string PendingKeyTypeName = "Bks.Engine.Sessions.BksTransactionKey";
    private const string RecordedTypeName = "Bks.Engine.Sessions.Transactions.BksRecordedExecution";

    [Fact]
    public void PendingKey_IsAReadonlyRecordStruct_WithTheIdAndTheCode()
    {
        var key = IdempotencyCacheShapeTests.EngineType(PendingKeyTypeName);

        Assert.True(key.IsValueType && key.GetCustomAttributes().Any(a => a.GetType().Name == "IsReadOnlyAttribute"), "BksTransactionKey deve ser readonly struct");
        Assert.NotNull(key.GetMethod("PrintMembers", BindingFlags.NonPublic | BindingFlags.Instance));
        Assert.Equal(typeof(long), key.GetProperty("TransactionSeqLogId")?.PropertyType);
        Assert.Equal(typeof(string), key.GetProperty("TransactionCode")?.PropertyType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void PendingKey_RefusesABlankCode(string? code)
    {
        var constructor = IdempotencyCacheShapeTests.EngineType(PendingKeyTypeName).GetConstructor([typeof(long), typeof(string)]);
        Assert.NotNull(constructor);

        var thrown = Assert.Throws<TargetInvocationException>(() => constructor!.Invoke([7L, code]));

        Assert.IsAssignableFrom<ArgumentException>(thrown.InnerException);
    }

    [Fact]
    public void ExecutionMode_HasThePendingAndReverseModes_WithCompleteAtZero()
    {
        var names = Enum.GetNames<BksExecutionMode>();

        Assert.Equal(["CancelPending", "Complete", "ConfirmPending", "Evaluate", "Pending", "Reverse"], names.Order());
        Assert.Equal(0, (int)BksExecutionMode.Complete);
    }

    [Fact]
    public void RecordedExecution_IsSealed_WithoutPublicConstructor_ReadingInputAndOutput()
    {
        var recorded = IdempotencyCacheShapeTests.EngineType(RecordedTypeName);

        Assert.True(recorded.IsSealed && recorded.IsClass, "BksRecordedExecution deve ser sealed class");
        Assert.Empty(recorded.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        var readers = recorded.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(method => method.IsGenericMethodDefinition)
            .Select(method => method.Name)
            .Order();
        Assert.Equal(["ReadInput", "ReadOutput"], readers);
    }

    [Fact]
    public void Builder_HasTheEnvelopeWithRehydrate()
    {
        var overloads = typeof(BksTransactionBuilder<,,>).GetMethods()
            .Where(method => method.Name == "Envelope")
            .Select(method => method.GetParameters().Length)
            .Order();

        Assert.Equal([1, 2], overloads);
    }

    [Fact]
    public void Builder_RefusesANullRehydrate()
    {
        var builder = new BksTransactionBuilder<string, TestEnvelope, string>();
        var envelope = typeof(BksTransactionBuilder<string, TestEnvelope, string>).GetMethods()
            .SingleOrDefault(method => method.Name == "Envelope" && method.GetParameters().Length == 2);
        Assert.NotNull(envelope);
        Func<BksEnvelopeSeed, string, TestEnvelope> create = (seed, _) => new TestEnvelope(seed);

        var thrown = Assert.Throws<TargetInvocationException>(() => envelope!.Invoke(builder, [create, null]));

        Assert.IsType<ArgumentNullException>(thrown.InnerException);
    }

    public sealed class TestEnvelope(BksEnvelopeSeed seed) : BksTransactionEnvelope<string>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { Value = 1 });
    }
}
