using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Bks.Engine.Tests;

/// <summary>Fica entre o motor e o banco para cortar a rede ou sumir com a resposta no meio da chamada.</summary>
public sealed class TcpProxy : IAsyncDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly ConcurrentBag<Socket> sockets = [];
    private readonly ConcurrentBag<Link> links = [];
    private readonly CancellationTokenSource stop = new();
    private readonly string targetHost;
    private readonly int targetPort;
    private readonly Task accepting;

    public TcpProxy(string targetHost, int targetPort)
    {
        this.targetHost = targetHost;
        this.targetPort = targetPort;
        listener.Start();
        accepting = AcceptAsync();
    }

    public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;

    /// <summary>Nas conexões já abertas, o banco recebe tudo e o motor não recebe mais nada. A conexão nova passa normal.</summary>
    public void DropReplies()
    {
        foreach (var link in links)
        {
            link.DropReplies = true;
        }
    }

    /// <summary>Derruba as conexões abertas, dos dois lados, com reset.</summary>
    public void Cut()
    {
        foreach (var socket in sockets)
        {
            try
            {
                socket.LingerState = new LingerOption(true, 0);
                socket.Close();
            }
            catch (ObjectDisposedException)
            {
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stop.CancelAsync();
        listener.Stop();
        Cut();
        await accepting.ContinueWith(static _ => { }, TaskScheduler.Default);
        stop.Dispose();
    }

    private async Task AcceptAsync()
    {
        while (!stop.IsCancellationRequested)
        {
            Socket client;
            try
            {
                client = await listener.AcceptSocketAsync(stop.Token);
            }
            catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }

            var server = new Socket(SocketType.Stream, ProtocolType.Tcp);
            await server.ConnectAsync(targetHost, targetPort, stop.Token);
            sockets.Add(client);
            sockets.Add(server);
            var link = new Link();
            links.Add(link);
            _ = PumpAsync(client, server, null);
            _ = PumpAsync(server, client, link);
        }
    }

    private async Task PumpAsync(Socket from, Socket to, Link? replies)
    {
        var buffer = new byte[16384];
        try
        {
            while (true)
            {
                var read = await from.ReceiveAsync(buffer, SocketFlags.None, stop.Token);
                if (read == 0)
                {
                    to.Shutdown(SocketShutdown.Send);
                    return;
                }

                if (replies is not { DropReplies: true })
                {
                    await to.SendAsync(buffer.AsMemory(0, read), SocketFlags.None, stop.Token);
                }
            }
        }
        catch (Exception exception) when (exception is OperationCanceledException or SocketException or ObjectDisposedException)
        {
            from.Close();
            to.Close();
        }
    }

    private sealed class Link
    {
        public volatile bool DropReplies;
    }
}
