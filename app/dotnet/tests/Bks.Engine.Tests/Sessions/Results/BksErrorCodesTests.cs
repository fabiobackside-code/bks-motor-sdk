using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Database.PostgreSql;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Internal.Session;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Architecture.Sources;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sessions.Results;

public sealed class BksErrorCodesTests
{
    private const string TypeName = "Bks.Engine.Sessions.Results.BksErrorCodes";

    public static TheoryData<string, int> Constants => new()
    {
        { "InvalidSessionHeader", 40001 },
        { "TransactionNotRegistered", 40002 },
        { "TransactionTypesMismatch", 40003 },
        { "BodyTypeMismatch", 40004 },
        { "PayloadViolatesInputSchema", 40005 },
        { "TwoTransitionsInMask", 40006 },
        { "IdempotencyKeyRequired", 40007 },
        { "IdempotencyKeyAlreadyRegistered", 40008 },
        { "ConcurrentSessionUse", 40009 },
        { "ExecutionInProgress", 40010 },
        { "OperationRequiresLog", 40011 },
        { "ReversalOfOtherCode", 40012 },
        { "ReversalRouteMismatch", 40013 },
        { "PendingDecisionNotAllowed", 40014 },
        { "UnexpectedSessionFailure", 50001 },
        { "UnexpectedExecutionFailure", 50002 },
        { "CatalogEntryNotFound", 50101 },
        { "CatalogEntryUnreadable", 50102 },
        { "SptNotFound", 50103 },
        { "SptTimeout", 50104 },
        { "DatabaseFailure", 50105 },
        { "SptReplyOutOfContract", 50106 },
        { "OutputViolatesOutputSchema", 50107 },
        { "TransitionWithoutSptCall", 50201 },
        { "SecondSptCall", 50202 },
        { "CallCancelledBeforeConfirm", 50203 },
        { "CompensationFailed", 50204 },
        { "CriticalPostProcessingFailed", 50205 },
        { "CriticalIdempotencyCacheFailed", 50301 },
        { "SptUnexpectedFailure", 50500 },
        { "SptCalledWithoutLog", 50600 },
        { "SecretUnavailable", 52001 },
        { "ConnectionStringRefused", 52002 },
        { "ReferenceDateUnavailable", 52003 },
        { "ReversalOriginalNotFound", 60600 },
        { "ReversalOriginalIsReversal", 60601 },
        { "ReversalOriginalNotConfirmed", 60602 },
        { "ReversalOriginalAlreadyReversed", 60603 },
        { "ReversalAlreadyConfirmed", 60604 },
        { "DecisionHeaderMismatch", 60700 },
        { "NoPendingTransaction", 60701 },
        { "ConfirmOfCancelledTransaction", 60702 },
        { "CancelOfReversedTransaction", 60703 },
        { "RehydrationReturnedNull", 60704 },
        { "CancelledByDecision", 60705 },
        { "TransactionNotFound", 60706 },
        { "CloseRequiresUnknownExecution", 60707 },
        { "ExecutionClosed", 60708 },
        { "TransactionNotCompleted", 60999 },
        { "IdentityRefused", 70001 },
        { "NotAuthorized", 70002 },
    };

    private static readonly Dictionary<string, Func<BksError>> Factories = new()
    {
        ["InvalidSessionHeader"] = SessionErrors.InvalidHeader,
        ["TransactionNotRegistered"] = () => TransactionErrors.NotRegistered("X"),
        ["TransactionTypesMismatch"] = () => TransactionErrors.TypesMismatch("X"),
        ["BodyTypeMismatch"] = () => ContractErrors.BodyMismatch("d"),
        ["PayloadViolatesInputSchema"] = () => ContractErrors.PayloadViolation("v"),
        ["TwoTransitionsInMask"] = () => ActionMask.Compose(BksAction.Execute | BksAction.Confirm, new CatalogEntry("T-MASK", 1, "bks.spt_mask", "{}", "{}", 30, false, false, false)).Errors[0],
        ["IdempotencyKeyRequired"] = () => TransactionErrors.KeyRequired("X"),
        ["IdempotencyKeyAlreadyRegistered"] = () => TransactionErrors.KeyAlreadyUsed("X"),
        ["ConcurrentSessionUse"] = TransactionErrors.ConcurrentUse,
        ["ExecutionInProgress"] = () => TransactionErrors.ExecutionInProgress("X"),
        ["PendingDecisionNotAllowed"] = TransactionErrors.PendingDecisionNotAllowed,
        ["UnexpectedSessionFailure"] = SessionErrors.Unexpected,
        ["UnexpectedExecutionFailure"] = TransactionErrors.Unexpected,
        ["CatalogEntryUnreadable"] = ContractErrors.UnreadableSchema,
        ["SptNotFound"] = () => PostgreSqlErrors.Of(new PostgresException("m", "ERROR", "ERROR", "42883"), "s.spt"),
        ["SptTimeout"] = () => PostgreSqlErrors.Of(new TimeoutException()),
        ["DatabaseFailure"] = () => PostgreSqlErrors.Of(new InvalidOperationException()),
        ["SptReplyOutOfContract"] = () => TransactionErrors.ReplyOutOfContract("r"),
        ["OutputViolatesOutputSchema"] = () => ContractErrors.OutputViolation("v"),
        ["TransitionWithoutSptCall"] = () => TransactionErrors.TransitionWithoutCall(BksAction.Execute),
        ["SecondSptCall"] = () => TransactionErrors.SecondCall(BksAction.Execute),
        ["CallCancelledBeforeConfirm"] = TransactionErrors.CallCancelled,
        ["CompensationFailed"] = TransactionErrors.CompensationFailed,
        ["CriticalPostProcessingFailed"] = TransactionErrors.CriticalPostProcessingFailed,
        ["SecretUnavailable"] = SessionErrors.ConnectionStringUnavailable,
        ["ConnectionStringRefused"] = SessionErrors.ConnectionStringRefused,
        ["ReferenceDateUnavailable"] = SessionErrors.ReferenceDateUnavailable,
        ["TransactionNotCompleted"] = () => SessionErrors.Reportable(new BksEngineOptions { TenantId = "acme" }),
        ["IdentityRefused"] = SessionErrors.IdentityRefused,
        ["NotAuthorized"] = TransactionErrors.NotAuthorized,
    };

    public static TheoryData<string> FactoryNames => [.. Factories.Keys];

    public static TheoryData<string, string> SqlCodes => new()
    {
        { "SptUnexpectedFailure", "templates/spt_template.sql" },
        { "SptCalledWithoutLog", "templates/spt_template.sql" },
        { "ExecutionClosed", "templates/spt_template.sql" },
        { "ReversalOriginalNotFound", "procedures/230-spx_reverse_transaction.sql" },
        { "ReversalOriginalIsReversal", "procedures/230-spx_reverse_transaction.sql" },
        { "ReversalOriginalNotConfirmed", "procedures/230-spx_reverse_transaction.sql" },
        { "ReversalOriginalAlreadyReversed", "procedures/230-spx_reverse_transaction.sql" },
        { "ReversalAlreadyConfirmed", "procedures/230-spx_reverse_transaction.sql" },
        { "TransactionNotCompleted", "procedures/210-spx_log_transaction.sql" },
    };

    [Fact]
    public void Type_IsPublicStatic_InTheResultsNamespace()
    {
        var type = CodesType();

        Assert.True(type.IsPublic && type.IsAbstract && type.IsSealed, "BksErrorCodes deve ser public static");
        Assert.Equal(typeof(BksError).Namespace, type.Namespace);
    }

    [Fact]
    public void Type_HasExactlyTheApprovedConstants()
    {
        var expected = Constants.Select(row => row.Data.Item1).Order().ToList();
        var actual = CodesType().GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(int))
            .Select(field => field.Name)
            .Order()
            .ToList();

        Assert.Equal(expected, actual);
    }

    [Theory]
    [MemberData(nameof(Constants))]
    public void Constant_HasTheApprovedValue(string name, int value)
    {
        Assert.Equal(value, Code(name));
    }

    [Theory]
    [MemberData(nameof(FactoryNames))]
    public void Factory_ProducesTheConstant(string name)
    {
        Assert.Equal(Code(name), Factories[name]().Code);
    }

    [Theory]
    [MemberData(nameof(SqlCodes))]
    public void EngineSql_WritesTheConstant(string name, string script)
    {
        var path = Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "..", "sql", "postgresql", script);

        Assert.Matches(new Regex($@"'code',\s*{Code(name)}\b"), File.ReadAllText(path));
    }

    [Fact]
    public void DefaultFailureCode_IsTheConstant()
    {
        Assert.Equal(Code("TransactionNotCompleted"), new BksEngineOptions { TenantId = "acme" }.DefaultFailureCode);
    }

    private static Type CodesType()
    {
        var type = typeof(BksError).Assembly.GetType(TypeName);
        Assert.True(type is not null, $"{TypeName} não existe");
        return type!;
    }

    private static int Code(string name)
    {
        var field = CodesType().GetField(name, BindingFlags.Public | BindingFlags.Static);
        Assert.True(field is { IsLiteral: true }, $"{name} não é constante de BksErrorCodes");
        return (int)field!.GetRawConstantValue()!;
    }
}
