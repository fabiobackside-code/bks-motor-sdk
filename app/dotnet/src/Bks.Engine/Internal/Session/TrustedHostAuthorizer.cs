using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Session;

/// <summary>O autorizador padrão, do host confiável: autoriza tudo.</summary>
internal sealed class TrustedHostAuthorizer : IBksAuthorizer
{
    public Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, string transactionCode, BksAction action, CancellationToken ct) =>
        Task.FromResult(BksResult<bool>.Success(true));
}
