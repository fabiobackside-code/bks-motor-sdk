using System.Data.Common;
using System.Net.Http;
using System.Threading.Tasks;

namespace Bks.Engine.Tests.Architecture.Samples;

/// <summary>Porta com um método síncrono.</summary>
public interface IBksSyncPort
{
    /// <summary>Síncrono de propósito.</summary>
    void Run();
}

/// <summary>Porta com todos os retornos assíncronos aceitos.</summary>
public interface IBksAsyncPort
{
    /// <summary>Task.</summary>
    Task RunAsync();

    /// <summary>Task de T.</summary>
    Task<int> CountAsync();

    /// <summary>ValueTask.</summary>
    ValueTask PingAsync();

    /// <summary>ValueTask de T.</summary>
    ValueTask<int> SizeAsync();
}

/// <summary>Porta que expõe um tipo de driver como parâmetro.</summary>
public interface IBksDriverParameterPort
{
    /// <summary>Driver na assinatura.</summary>
    Task UseAsync(DbConnection connection);
}

/// <summary>Porta que expõe um tipo de transporte dentro da task devolvida.</summary>
public interface IBksTransportReturnPort
{
    /// <summary>Transporte na assinatura.</summary>
    Task<HttpClient> CreateAsync();
}
