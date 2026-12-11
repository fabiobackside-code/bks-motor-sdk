using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.ExceptionServices;
using Bks.Engine.Hosting;
using Bks.Engine.Tests.Extensibility;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Hosting.AddBksTransactionTests;

namespace Bks.Engine.Tests.Hosting;

public sealed class StepRegistrationTests
{
    private const string Note = "SAMPLE.NOTE";

    private static readonly BksEngineOptions Options = new()
    {
        TenantId = "acme",
        Secrets = new Dictionary<string, string> { ["ConnectionString"] = "Host=localhost;Port=1;Database=bks;Timeout=1" },
    };

    [Fact]
    public void Validation_RegisteredTwice_ThrowsCompositionException_WithTheCode()
    {
        var step = Derive("Bks.Engine.Sessions.Transactions.BksValidationStep`1", [typeof(NoteInput)], "ValidateAsync");

        var exception = Assert.Throws<BksCompositionException>(() => Register(note => Twice(note, "Validation", step, [])).Dispose());

        Assert.Contains(Note, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PostProcessing_RegisteredTwice_ThrowsCompositionException_WithTheCode()
    {
        var step = Derive("Bks.Engine.Sessions.Transactions.BksPostProcessingStep`2", [typeof(NoteEnvelope), typeof(NoteOutput)], "ProcessAsync");

        var exception = Assert.Throws<BksCompositionException>(() => Register(note => Twice(note, "PostProcessing", step, [true])).Dispose());

        Assert.Contains(Note, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void OneValidation_AndOnePostProcessing_Compose()
    {
        var validation = Derive("Bks.Engine.Sessions.Transactions.BksValidationStep`1", [typeof(NoteInput)], "ValidateAsync");
        var postProcessing = Derive("Bks.Engine.Sessions.Transactions.BksPostProcessingStep`2", [typeof(NoteEnvelope), typeof(NoteOutput)], "ProcessAsync");

        using var provider = Register(note =>
        {
            Invoke(note, "Validation", validation, []);
            Invoke(note, "PostProcessing", postProcessing, [false]);
        });

        Assert.NotNull(provider);
    }

    private static ServiceProvider Register(Action<BksTransactionBuilder<NoteInput, NoteEnvelope, NoteOutput>> steps)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(Options).AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, note =>
        {
            note.Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<NoteExecutor>();
            steps(note);
        });
        return services.BuildServiceProvider();
    }

    private static void Twice(BksTransactionBuilder<NoteInput, NoteEnvelope, NoteOutput> note, string method, Type step, object[] arguments)
    {
        Invoke(note, method, step, arguments);
        Invoke(note, method, step, arguments);
    }

    private static void Invoke(BksTransactionBuilder<NoteInput, NoteEnvelope, NoteOutput> note, string method, Type step, object[] arguments)
    {
        var generic = typeof(BksTransactionBuilder<NoteInput, NoteEnvelope, NoteOutput>).GetMethods().SingleOrDefault(candidate => candidate.Name == method);
        Assert.NotNull(generic);
        try
        {
            generic!.MakeGenericMethod(step).Invoke(note, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
        }
    }

    private static Type Derive(string baseName, Type[] arguments, string hookName)
    {
        var baseType = IdempotencyCacheShapeTests.EngineType(baseName).MakeGenericType(arguments);
        var hook = baseType.GetMethod(hookName, BindingFlags.NonPublic | BindingFlags.Instance);
        Assert.NotNull(hook);
        var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("Steps" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run)
            .DefineDynamicModule("Steps");
        var type = module.DefineType("Step", TypeAttributes.Public | TypeAttributes.Sealed | TypeAttributes.Class, baseType);
        type.DefineDefaultConstructor(MethodAttributes.Public);
        var parameters = hook!.GetParameters().Select(parameter => parameter.ParameterType).ToArray();
        var body = type.DefineMethod(hookName, MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig, hook.ReturnType, parameters);
        var il = body.GetILGenerator();
        il.Emit(OpCodes.Newobj, typeof(NotSupportedException).GetConstructor(Type.EmptyTypes)!);
        il.Emit(OpCodes.Throw);
        type.DefineMethodOverride(body, hook);
        return type.CreateType();
    }
}
