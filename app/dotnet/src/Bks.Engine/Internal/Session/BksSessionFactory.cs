using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Internal.Session;

/// <summary>Abre a sessão pela cascata: o primeiro passo que recusa encerra, e o escopo é descartado.</summary>
internal sealed class BksSessionFactory(BksEngineOptions options, IServiceScopeFactory scopes, IConnectionPolicy policy)
    : IBksSessionFactory
{
    public async Task<BksResult<IBksSession>> OpenAsync(BksRequestHeader header, CancellationToken ct)
    {
        using var activity = SessionTelemetry.StartOpen(header.Channel);
        var started = Stopwatch.GetTimestamp();
        var result = await OpenCoreAsync(header, ct);
        SessionTelemetry.RecordOpen(activity, header.Channel, result, Stopwatch.GetElapsedTime(started));
        return result;
    }

    private async Task<BksResult<IBksSession>> OpenCoreAsync(BksRequestHeader header, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(header.DeviceId))
        {
            return Fail(SessionErrors.InvalidHeader());
        }

        var opening = new SessionOpening(header, scopes.CreateAsyncScope());
        var error = await RunGuardedAsync(opening, ct);
        if (error is not null)
        {
            await opening.Scope.DisposeAsync();
            return Fail(error);
        }

        return BksResult<IBksSession>.Success(new BksSession(opening));
    }

    private async Task<BksError?> RunGuardedAsync(SessionOpening opening, CancellationToken ct)
    {
        try
        {
            return await ResolveIdentityAsync(opening, ct)
                ?? await GetConnectionStringAsync(opening, ct)
                ?? CheckConnectionString(opening)
                ?? await ResolveReferenceDateAsync(opening, ct);
        }
        catch (OperationCanceledException)
        {
            await opening.Scope.DisposeAsync();
            throw;
        }
        catch (Exception exception)
        {
            SessionTelemetry.TagException(exception);
            return SessionErrors.Unexpected();
        }
    }

    private async Task<BksError?> ResolveIdentityAsync(SessionOpening opening, CancellationToken ct)
    {
        var result = await opening.Require<IBksIdentityResolver>().ResolveAsync(opening.Header, ct);
        if (!result.IsSuccess)
        {
            SessionTelemetry.TagRefusal("resolver_refused");
            return SessionErrors.IdentityRefused();
        }

        if (!string.Equals(result.Value!.TenantId, options.TenantId, StringComparison.Ordinal))
        {
            SessionTelemetry.TagRefusal("tenant_mismatch");
            return SessionErrors.IdentityRefused();
        }

        opening.Identity = result.Value;
        return null;
    }

    private static async Task<BksError?> GetConnectionStringAsync(SessionOpening opening, CancellationToken ct)
    {
        using var span = SessionTelemetry.StartSecret();
        var result = await opening.Require<IBksSecretProvider>().GetConnectionStringAsync(ct);
        if (!result.IsSuccess)
        {
            return SessionErrors.ConnectionStringUnavailable();
        }

        opening.ConnectionString = result.Value;
        return null;
    }

    private BksError? CheckConnectionString(SessionOpening opening) =>
        policy.Accepts(opening.ConnectionString!.Reveal()) ? null : SessionErrors.ConnectionStringRefused();

    private static async Task<BksError?> ResolveReferenceDateAsync(SessionOpening opening, CancellationToken ct)
    {
        var provider = opening.Find<IBksReferenceDateProvider>();
        if (provider is null)
        {
            return null;
        }

        var result = await provider.GetReferenceDateAsync(opening.Identity!, ct);
        if (!result.IsSuccess)
        {
            return SessionErrors.ReferenceDateUnavailable();
        }

        opening.ReferenceDate = result.Value;
        return null;
    }

    private BksResult<IBksSession> Fail(BksError error) =>
        BksResult<IBksSession>.Failure([error, SessionErrors.Reportable(options)]);
}
