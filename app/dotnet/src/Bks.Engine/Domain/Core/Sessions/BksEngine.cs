using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;
using Bks.Engine.Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Domain.Core.Sessions;

internal sealed class BksEngine(
    IServiceScopeFactory scopes, IEngineDatabaseFactory databases, StepPlans plans, WriteService write, DecisionService decide, QueryService query,
    EngineSource source, TimeProvider clock) : IBksEngine
{
    public async Task<BksResult<IBksSession>> OpenSessionAsync(BksSessionRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        var scope = scopes.CreateAsyncScope();
        var opened = false;
        try
        {
            var result = await OpenAsync(request, scope, ct).ConfigureAwait(false);
            opened = result.IsSuccess;
            return result;
        }
        finally
        {
            if (!opened)
            {
                await scope.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private async Task<BksResult<IBksSession>> OpenAsync(BksSessionRequest request, AsyncServiceScope scope, CancellationToken ct)
    {
        var services = scope.ServiceProvider;
        var identity = await services.GetRequiredService<IBksIdentityResolver>().ResolveAsync(request, ct).ConfigureAwait(false);
        if (!identity.IsSuccess)
        {
            return BksResult<IBksSession>.Failure(identity.Errors);
        }

        if (identity.Value!.TenantId != request.TenantId)
        {
            return BksResult<IBksSession>.Failure(
                BksError.Engine(BksErrorCodes.IdentityMismatch, "A identidade não pertence ao tenant pedido."));
        }

        var tenant = await services.GetRequiredService<IBksTenantDirectory>().ResolveAsync(request.TenantId, ct).ConfigureAwait(false);
        if (!tenant.IsSuccess)
        {
            return BksResult<IBksSession>.Failure(tenant.Errors);
        }

        var caller = new Caller(
            identity.Value!.TenantId, identity.Value.UserId, request.Channel, request.ApproverId, request.DeviceId, request.ReferenceDate,
            request.CorrelationId ?? Guid.CreateVersion7(), request.Custom, source.Name, clock);
        return BksResult<IBksSession>.Success(new BksSession(
            scope, databases.For(tenant.Value!.ConnectionString), tenant.Value.SensitiveKey, identity.Value, caller, plans, write, decide, query));
    }
}
