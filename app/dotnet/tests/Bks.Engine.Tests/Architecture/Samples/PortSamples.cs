using System.Data.Common;
using System.Net.Http;
using System.Threading.Tasks;

namespace Bks.Engine.Tests.Architecture.Samples;

/// <summary>Port with a synchronous method.</summary>
public interface IBksSyncPort
{
    /// <summary>Synchronous on purpose.</summary>
    void Run();
}

/// <summary>Port with every accepted asynchronous return.</summary>
public interface IBksAsyncPort
{
    /// <summary>Task.</summary>
    Task RunAsync();

    /// <summary>Task of T.</summary>
    Task<int> CountAsync();

    /// <summary>ValueTask.</summary>
    ValueTask PingAsync();

    /// <summary>ValueTask of T.</summary>
    ValueTask<int> SizeAsync();
}

/// <summary>Port exposing a driver type as parameter.</summary>
public interface IBksDriverParameterPort
{
    /// <summary>Driver in the signature.</summary>
    Task UseAsync(DbConnection connection);
}

/// <summary>Port exposing a transport type inside the returned task.</summary>
public interface IBksTransportReturnPort
{
    /// <summary>Transport in the signature.</summary>
    Task<HttpClient> CreateAsync();
}
