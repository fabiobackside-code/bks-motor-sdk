using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Extensibility;
using Xunit;

namespace Bks.Engine.Tests.PublicApi;

public sealed class StepsSurfaceTests
{
    private const string Namespace = "Bks.Engine.Sessions.Transactions.";
    private const string ValidationTypeName = Namespace + "BksValidationStep`1";
    private const string PostProcessingTypeName = Namespace + "BksPostProcessingStep`2";
    private const string DecisionTypeName = Namespace + "BksPendingDecision`1";

    [Fact]
    public void ValidationStep_IsAbstract_WithTheValidateHook()
    {
        var step = IdempotencyCacheShapeTests.EngineType(ValidationTypeName);
        var input = step.GetGenericArguments()[0];

        Assert.True(step.IsPublic && step.IsAbstract && step.IsClass, "BksValidationStep deve ser public abstract class");
        Assert.Empty(step.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        var validate = Hook(step, "ValidateAsync");
        Assert.Equal([input, typeof(CancellationToken)], validate.GetParameters().Select(parameter => parameter.ParameterType));
        Assert.Equal(typeof(Task<BksResult<bool>>), validate.ReturnType);
    }

    [Fact]
    public void PostProcessingStep_IsAbstract_WithTheProcessHook()
    {
        var step = IdempotencyCacheShapeTests.EngineType(PostProcessingTypeName);
        var arguments = step.GetGenericArguments();
        var decision = IdempotencyCacheShapeTests.EngineType(DecisionTypeName).MakeGenericType(arguments[1]);

        Assert.True(step.IsPublic && step.IsAbstract && step.IsClass, "BksPostProcessingStep deve ser public abstract class");
        Assert.Empty(step.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        Assert.Equal([typeof(BksTransactionEnvelope<>).MakeGenericType(arguments[1])], arguments[0].GetGenericParameterConstraints());
        var process = Hook(step, "ProcessAsync");
        Assert.Equal(
            [arguments[0], typeof(BksResult<>).MakeGenericType(arguments[1]), decision, typeof(CancellationToken)],
            process.GetParameters().Select(parameter => parameter.ParameterType));
        Assert.Equal(typeof(Task<BksResult<bool>>), process.ReturnType);
    }

    [Fact]
    public void PendingDecision_IsSealed_WithoutPublicConstructor_ConfirmingAndCancelling()
    {
        var decision = IdempotencyCacheShapeTests.EngineType(DecisionTypeName);
        var output = decision.GetGenericArguments()[0];
        var result = typeof(Task<>).MakeGenericType(typeof(BksResult<>).MakeGenericType(output));

        Assert.True(decision.IsPublic && decision.IsSealed && decision.IsClass, "BksPendingDecision deve ser public sealed class");
        Assert.Empty(decision.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        var confirm = decision.GetMethod("ConfirmAsync", [typeof(CancellationToken)]);
        var cancel = decision.GetMethod("CancelAsync", [typeof(BksError), typeof(CancellationToken)]);
        Assert.Equal(result, confirm?.ReturnType);
        Assert.Equal(result, cancel?.ReturnType);
    }

    [Fact]
    public void Builder_Validation_AcceptsOnlyTheValidationStepOfTheInput()
    {
        var builder = typeof(BksTransactionBuilder<,,>);
        var validation = builder.GetMethods().SingleOrDefault(method => method.Name == "Validation");

        Assert.NotNull(validation);
        Assert.Empty(validation!.GetParameters());
        Assert.Equal(builder.MakeGenericType(builder.GetGenericArguments()), validation.ReturnType);
        var constraint = Assert.Single(validation.GetGenericArguments()).GetGenericParameterConstraints();
        Assert.Equal(
            [IdempotencyCacheShapeTests.EngineType(ValidationTypeName).MakeGenericType(builder.GetGenericArguments()[0])],
            constraint);
    }

    [Fact]
    public void Builder_PostProcessing_TakesTheCriticality_AndAcceptsOnlyThePostProcessingStepOfTheTransaction()
    {
        var builder = typeof(BksTransactionBuilder<,,>);
        var arguments = builder.GetGenericArguments();
        var postProcessing = builder.GetMethods().SingleOrDefault(method => method.Name == "PostProcessing");

        Assert.NotNull(postProcessing);
        var parameter = Assert.Single(postProcessing!.GetParameters());
        Assert.Equal(typeof(bool), parameter.ParameterType);
        Assert.Equal("critical", parameter.Name);
        Assert.False(parameter.HasDefaultValue, "a criticidade não tem padrão");
        Assert.Equal(builder.MakeGenericType(arguments), postProcessing.ReturnType);
        var constraint = Assert.Single(postProcessing.GetGenericArguments()).GetGenericParameterConstraints();
        Assert.Equal(
            [IdempotencyCacheShapeTests.EngineType(PostProcessingTypeName).MakeGenericType(arguments[1], arguments[2])],
            constraint);
    }

    [Fact]
    public void Session_HasEvaluate_ReturningTheVerdict()
    {
        var evaluate = typeof(IBksSession).GetMethods().SingleOrDefault(method => method.Name == "EvaluateAsync");

        Assert.NotNull(evaluate);
        var input = Assert.Single(evaluate!.GetGenericArguments());
        Assert.Equal([typeof(string), input, typeof(CancellationToken)], evaluate.GetParameters().Select(parameter => parameter.ParameterType));
        Assert.Equal(typeof(Task<BksResult<bool>>), evaluate.ReturnType);
    }

    [Fact]
    public void ExecutionMode_HasEvaluate_AfterReverse()
    {
        Assert.True(Enum.IsDefined(typeof(BksExecutionMode), "Evaluate"), "BksExecutionMode.Evaluate não existe");
        Assert.Equal(5, (int)Enum.Parse<BksExecutionMode>("Evaluate"));
    }

    private static MethodInfo Hook(Type step, string name)
    {
        var hook = step.GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(hook);
        Assert.True(hook!.IsAbstract && hook.IsFamily, $"{name} deve ser protected abstract");
        return hook;
    }
}
