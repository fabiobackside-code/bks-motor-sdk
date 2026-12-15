using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>A chamada à <c>spt</c>, já amarrada à action de quem a recebe.</summary>
/// <typeparam name="T">O tipo em que o motor lê a <c>p_payload_out</c>.</typeparam>
/// <param name="ct">Cancela a chamada.</param>
public delegate Task<BksResult<T>> BksSptCall<T>(CancellationToken ct);
