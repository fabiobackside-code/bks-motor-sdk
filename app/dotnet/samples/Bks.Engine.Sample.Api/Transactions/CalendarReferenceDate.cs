using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>A data de referência é a data do calendário local no relógio que a aplicação registrou.</summary>
public sealed class CalendarReferenceDate(TimeProvider clock) : IBksReferenceDateProvider
{
    /// <summary>Devolve a data de hoje no fuso local do relógio.</summary>
    public Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct) =>
        Task.FromResult(BksResult<DateOnly>.Success(DateOnly.FromDateTime(clock.GetLocalNow().DateTime)));
}
