using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Contract;

/// <summary>O batimento: confere o tipo do corpo da mensagem contra o <c>input_schema</c>; vazio é sucesso.</summary>
internal interface IContractMatcher
{
    Task<IReadOnlyList<BksError>> MatchAsync(string inputSchema, Type bodyType, CancellationToken ct);
}
