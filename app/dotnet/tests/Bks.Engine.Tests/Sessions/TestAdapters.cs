using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Tests.Sessions;

internal sealed class CallLog
{
    public int IdentityCalls { get; set; }

    public int SecretCalls { get; set; }

    public int DateCalls { get; set; }

    public BksIdentity? DateIdentity { get; set; }

    public List<ScopedProbe> Probes { get; } = [];
}

internal sealed class ScopedProbe : IAsyncDisposable
{
    public int Disposals { get; private set; }

    public ValueTask DisposeAsync()
    {
        Disposals++;
        return ValueTask.CompletedTask;
    }
}

internal sealed class SpyIdentityResolver(CallLog log) : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct)
    {
        log.IdentityCalls++;
        return Task.FromResult(BksResult<BksIdentity>.Success(new BksIdentity { Subject = header.UserId ?? "spy", TenantId = "acme" }));
    }
}

internal sealed class RejectingIdentityResolver : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct) =>
        Task.FromResult(BksResult<BksIdentity>.Failure(
            new BksError(BksErrorType.Security, BksErrorOrigin.Application, 79999, "Credencial recusada pelo consumidor.")));
}

internal sealed class OtherTenantIdentityResolver : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct) =>
        Task.FromResult(BksResult<BksIdentity>.Success(new BksIdentity { Subject = "u-1", TenantId = "outro" }));
}

internal sealed class ProbeIdentityResolver(ScopedProbe probe, CallLog log) : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct)
    {
        log.Probes.Add(probe);
        return Task.FromResult(BksResult<BksIdentity>.Success(new BksIdentity { Subject = "u-1", TenantId = "acme" }));
    }
}

internal sealed class ThrowingIdentityResolver : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct) =>
        throw new InvalidOperationException("falha do adaptador");
}

internal sealed class CancelingIdentityResolver : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct) =>
        throw new OperationCanceledException();
}

internal sealed class CancelingProbeIdentityResolver(ScopedProbe probe, CallLog log) : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct)
    {
        log.Probes.Add(probe);
        throw new OperationCanceledException();
    }
}

internal sealed class CallerCancelingIdentityResolver(CancellationTokenSource caller) : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct)
    {
        caller.Cancel();
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(BksResult<BksIdentity>.Success(new BksIdentity { Subject = "u-1", TenantId = "acme" }));
    }
}

internal sealed class SpySecretProvider(CallLog log) : IBksSecretProvider
{
    public Task<BksResult<BksSecret>> GetSecretAsync(string name, CancellationToken ct) => GetConnectionStringAsync(ct);

    public Task<BksResult<BksSecret>> GetConnectionStringAsync(CancellationToken ct)
    {
        log.SecretCalls++;
        return Task.FromResult(BksResult<BksSecret>.Success(new BksSecret(SessionTestKit.LocalConnection)));
    }
}

internal sealed class ThrowingSecretProvider : IBksSecretProvider
{
    public Task<BksResult<BksSecret>> GetSecretAsync(string name, CancellationToken ct) => throw new InvalidOperationException("falha do cofre");

    public Task<BksResult<BksSecret>> GetConnectionStringAsync(CancellationToken ct) => throw new InvalidOperationException("falha do cofre");
}

internal sealed class FixedDateProvider(CallLog log) : IBksReferenceDateProvider
{
    public static readonly DateOnly Date = new(2026, 10, 28);

    public Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct)
    {
        log.DateCalls++;
        log.DateIdentity = identity;
        return Task.FromResult(BksResult<DateOnly>.Success(Date));
    }
}

internal sealed class FailingDateProvider : IBksReferenceDateProvider
{
    public Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct) =>
        Task.FromResult(BksResult<DateOnly>.Failure(
            new BksError(BksErrorType.Infrastructure, BksErrorOrigin.Application, 59999, "Calendário indisponível.")));
}

internal sealed class ThrowingDateProvider : IBksReferenceDateProvider
{
    public Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct) =>
        throw new InvalidOperationException("falha do calendário");
}

internal sealed class ProbeDateProvider(ScopedProbe probe, CallLog log) : IBksReferenceDateProvider
{
    public Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct)
    {
        log.Probes.Add(probe);
        return Task.FromResult(BksResult<DateOnly>.Success(FixedDateProvider.Date));
    }
}
