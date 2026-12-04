using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Extensibility;
using Xunit;

namespace Bks.Engine.Tests.PublicApi;

public sealed class RecoverySurfaceTests
{
    private const string Namespace = "Bks.Engine.Sessions.Transactions.";
    private const string StateTypeName = Namespace + "BksTransactionState";
    private const string HeaderTypeName = Namespace + "BksExecutionHeader";
    private const string StepTypeName = Namespace + "BksTransactionStep";
    private const string StatusTypeName = Namespace + "BksStatus";
    private const string AllowedTypeName = Namespace + "BksAllowedAction";
    private const string RecordedTypeName = Namespace + "BksRecordedExecution";

    [Fact]
    public void State_IsASealedRecord_WithTheApprovedProperties()
    {
        var state = IdempotencyCacheShapeTests.EngineType(StateTypeName);

        Assert.True(state.IsSealed && IsRecord(state), "BksTransactionState deve ser sealed record");
        Assert.Empty(state.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        Assert.Equal(
            new Dictionary<string, Type>
            {
                ["AllowedActions"] = typeof(IReadOnlyList<>).MakeGenericType(IdempotencyCacheShapeTests.EngineType(AllowedTypeName)),
                ["CompletedAt"] = typeof(DateTimeOffset?),
                ["CreatedAt"] = typeof(DateTimeOffset),
                ["Header"] = IdempotencyCacheShapeTests.EngineType(HeaderTypeName),
                ["Recorded"] = IdempotencyCacheShapeTests.EngineType(RecordedTypeName),
                ["ReferenceDate"] = typeof(DateOnly?),
                ["ReversalOf"] = typeof(long?),
                ["ReversalTransactionId"] = typeof(long?),
                ["Status"] = IdempotencyCacheShapeTests.EngineType(StatusTypeName),
                ["Steps"] = typeof(IReadOnlyList<>).MakeGenericType(IdempotencyCacheShapeTests.EngineType(StepTypeName)),
                ["TransactionCode"] = typeof(string),
                ["TransactionSeqLogId"] = typeof(long?),
            }.OrderBy(pair => pair.Key),
            PublicProperties(state).OrderBy(pair => pair.Key));
    }

    [Fact]
    public void Header_IsASealedRecord_WithoutCredential()
    {
        var header = IdempotencyCacheShapeTests.EngineType(HeaderTypeName);

        Assert.True(header.IsSealed && IsRecord(header), "BksExecutionHeader deve ser sealed record");
        Assert.Equal(
            ["ApproverId", "Channel", "DeviceId", "IdempotencyKey", "UserId"],
            PublicProperties(header).Select(pair => pair.Key).Order());
        Assert.All(PublicProperties(header), pair => Assert.Equal(typeof(string), pair.Value));
    }

    [Fact]
    public void Step_IsASealedRecord_WithTheApprovedProperties()
    {
        var step = IdempotencyCacheShapeTests.EngineType(StepTypeName);

        Assert.True(step.IsSealed && IsRecord(step), "BksTransactionStep deve ser sealed record");
        Assert.Empty(step.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        Assert.Equal(
            new Dictionary<string, Type>
            {
                ["Action"] = typeof(BksAction),
                ["At"] = typeof(DateTimeOffset),
                ["Code"] = typeof(int?),
                ["KeyStatus"] = typeof(int),
                ["Message"] = typeof(string),
            }.OrderBy(pair => pair.Key),
            PublicProperties(step).OrderBy(pair => pair.Key));
    }

    [Fact]
    public void Status_HasTheEightStates()
    {
        var status = IdempotencyCacheShapeTests.EngineType(StatusTypeName);

        Assert.True(status.IsEnum, "BksStatus deve ser enum");
        Assert.Equal(
            ["Cancelled", "CompensationFailed", "Confirmed", "Executed", "Executing", "ExecutionUnknown", "Pending", "Reversed"],
            Enum.GetNames(status).Order());
    }

    [Fact]
    public void AllowedAction_HasTheFourActions()
    {
        var allowed = IdempotencyCacheShapeTests.EngineType(AllowedTypeName);

        Assert.True(allowed.IsEnum, "BksAllowedAction deve ser enum");
        Assert.Equal(["Cancel", "Close", "Confirm", "Reverse"], Enum.GetNames(allowed).Order());
    }

    [Fact]
    public void ExecutionMode_HasReverse_AfterTheDecisionModes()
    {
        Assert.True(Enum.IsDefined(typeof(BksExecutionMode), "Reverse"), "BksExecutionMode.Reverse não existe");
        Assert.Equal(4, (int)Enum.Parse<BksExecutionMode>("Reverse"));
    }

    [Fact]
    public void Context_HasAnOptionalReversalOf()
    {
        var property = typeof(BksTransactionContext).GetProperty("ReversalOf");

        Assert.Equal(typeof(long?), property?.PropertyType);
    }

    [Fact]
    public void Builder_HasReverses_ReturningTheBuilder()
    {
        var builderType = typeof(BksTransactionBuilder<string, ReverseEnvelope, string>);
        var reverses = builderType.GetMethod("Reverses", [typeof(string)]);

        Assert.NotNull(reverses);
        Assert.Equal(builderType, reverses!.ReturnType);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Builder_Reverses_RefusesABlankCode(string? code)
    {
        var builder = new BksTransactionBuilder<string, ReverseEnvelope, string>();
        var reverses = typeof(BksTransactionBuilder<string, ReverseEnvelope, string>).GetMethod("Reverses", [typeof(string)]);
        Assert.NotNull(reverses);

        var thrown = Assert.Throws<TargetInvocationException>(() => reverses!.Invoke(builder, [code]));

        Assert.IsAssignableFrom<ArgumentException>(thrown.InnerException);
    }

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;

    private static IEnumerable<KeyValuePair<string, Type>> PublicProperties(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.Name != "EqualityContract")
            .Select(property => new KeyValuePair<string, Type>(property.Name, property.PropertyType));

    public sealed class ReverseEnvelope(BksEnvelopeSeed seed) : BksTransactionEnvelope<string>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { Value = 1 });
    }
}
