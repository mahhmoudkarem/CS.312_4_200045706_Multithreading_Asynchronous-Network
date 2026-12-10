using System.Net;
using System.Net.Sockets;
using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Network.Server;

/// <summary>One connected client as seen by the server.</summary>
public sealed class ClientSession
{
    private int _messagesReceived;
    private int _loginFailures;

    internal ClientSession(int id, TcpClient tcp)
    {
        Id = id;
        Tcp = tcp;
        Stream = tcp.GetStream();
        RemoteEndPoint = tcp.Client.RemoteEndPoint;
    }

    public int Id { get; }
    public EndPoint? RemoteEndPoint { get; }
    public DateTime ConnectedAt { get; } = DateTime.Now;

    /// <summary>Set after a successful login (null while the client is anonymous).</summary>
    public CurrentUserInfo? User { get; set; }

    public int MessagesReceived => Volatile.Read(ref _messagesReceived);

    internal TcpClient Tcp { get; }
    internal NetworkStream Stream { get; }

    /// <summary>Only one write at a time per client, otherwise two messages could be interleaved on the stream.</summary>
    internal SemaphoreSlim WriteLock { get; } = new(1, 1);

    internal Task? ReceiveTask { get; set; }

    internal void CountMessage() => Interlocked.Increment(ref _messagesReceived);

    public int RegisterLoginFailure() => Interlocked.Increment(ref _loginFailures);

    public void ResetLoginFailures() => Interlocked.Exchange(ref _loginFailures, 0);

    public string DisplayName => User?.DisplayName ?? "(not logged in)";

    internal void Close()
    {
        Stream.Close();
        Tcp.Close();
    }
}
