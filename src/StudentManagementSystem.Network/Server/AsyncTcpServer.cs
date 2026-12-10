using System.Net;
using System.Net.Sockets;
using StudentManagementSystem.Network.Protocol;

namespace StudentManagementSystem.Network.Server;

/// <summary>
/// Asynchronous multi-client TCP server (TcpListener + AcceptTcpClientAsync). Every client gets its own
/// receive Task. The list of connected clients is shared between many tasks and is protected by a lock.
/// All events are raised on background threads - the GUI must marshal to the UI thread.
/// </summary>
public sealed class AsyncTcpServer
{
    private readonly object _clientsLock = new();
    private readonly List<ClientSession> _clients = new();

    private TcpListener? _listener;
    private CancellationTokenSource? _cts;
    private Task? _acceptTask;
    private int _nextClientId;
    private volatile bool _isRunning;

    public bool IsRunning => _isRunning;
    public int Port { get; private set; }

    public event Action<string>? LogMessage;
    public event Action<ClientSession>? ClientConnected;
    public event Action<ClientSession, string>? ClientDisconnected;
    public event Action<ClientSession>? ClientUpdated;

    /// <summary>Called for every message received from a client.</summary>
    public Func<ClientSession, NetMessage, Task>? MessageHandler { get; set; }

    private void Log(string text) => LogMessage?.Invoke(text);

    public void NotifyClientUpdated(ClientSession session) => ClientUpdated?.Invoke(session);

    /// <summary>Snapshot of the connected clients (safe to enumerate on any thread).</summary>
    public IReadOnlyList<ClientSession> GetClients()
    {
        lock (_clientsLock)
        {
            return _clients.ToArray();
        }
    }

    public int ClientCount
    {
        get
        {
            lock (_clientsLock)
            {
                return _clients.Count;
            }
        }
    }

    // ------------------------------------------------------------------ start / stop

    /// <summary>Starts listening. Throws SocketException when the port is already in use.</summary>
    public void Start(int port)
    {
        if (_isRunning)
            throw new InvalidOperationException("The server is already running.");

        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();

        _listener = listener;
        _cts = new CancellationTokenSource();
        Port = port;
        _isRunning = true;

        Log($"Server started. Listening on port {port} (all network interfaces).");
        var token = _cts.Token;
        _acceptTask = Task.Run(() => AcceptLoopAsync(listener, token));
    }

    public async Task StopAsync()
    {
        if (!_isRunning)
            return;

        _isRunning = false;
        Log("Stopping the server...");

        _cts?.Cancel();
        _listener?.Stop();

        var sessions = GetClients();

        // Tell the clients first so that they can disconnect cleanly.
        foreach (var session in sessions)
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
                await SendAsync(session, NetMessage.Create(MessageTypes.ServerShutdown, "The server is shutting down."), timeout.Token);
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
            {
                Log($"Client #{session.Id} could not be notified about the shutdown: {ex.Message}");
            }
            session.Close();
        }

        var pending = sessions.Select(s => s.ReceiveTask ?? Task.CompletedTask).ToList();
        if (_acceptTask != null)
            pending.Add(_acceptTask);

        try
        {
            await Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(3));
        }
        catch (TimeoutException)
        {
            Log("Some connections did not finish in time and were abandoned.");
        }

        _cts?.Dispose();
        _cts = null;
        _listener = null;
        _acceptTask = null;
        Log("Server stopped.");
    }

    // ------------------------------------------------------------------ accept / receive

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var tcp = await listener.AcceptTcpClientAsync(ct);
                var session = new ClientSession(Interlocked.Increment(ref _nextClientId), tcp);

                lock (_clientsLock)
                {
                    _clients.Add(session);
                }

                Log($"Client #{session.Id} connected from {session.RemoteEndPoint}.");
                ClientConnected?.Invoke(session);

                // Each client is served independently by its own Task.
                session.ReceiveTask = Task.Run(() => ReceiveLoopAsync(session, ct));
            }
        }
        catch (OperationCanceledException)
        {
            Log("Accept loop cancelled.");
        }
        catch (ObjectDisposedException)
        {
            Log("Listener closed.");
        }
        catch (SocketException ex)
        {
            Log($"Network error while accepting clients: {ex.Message}");
        }
    }

    private async Task ReceiveLoopAsync(ClientSession session, CancellationToken serverToken)
    {
        var reason = "Client disconnected.";
        try
        {
            while (true)
            {
                var message = await MessageFramer.ReadAsync(session.Stream, serverToken);
                if (message == null)
                {
                    reason = "The client closed the connection.";
                    break;
                }

                session.CountMessage();
                Log($"Received '{message.Type}' from client #{session.Id}.");

                var handler = MessageHandler;
                if (handler == null)
                    continue;

                try
                {
                    await handler(session, message);
                }
                catch (Exception ex) when (ex is not (OperationCanceledException or IOException or SocketException or ObjectDisposedException))
                {
                    // A bug while handling one request must not drop the connection.
                    Log($"Error while handling '{message.Type}' from client #{session.Id}: {ex.Message}");
                    await SendAsync(session, NetMessage.Create(MessageTypes.Error, "The server could not process your request.", false), serverToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
            reason = "The server was stopped.";
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            reason = $"Connection lost ({ex.Message}).";
        }
        catch (InvalidDataException ex)
        {
            reason = $"Invalid data received: {ex.Message}";
        }
        finally
        {
            RemoveClient(session, reason);
        }
    }

    private void RemoveClient(ClientSession session, string reason)
    {
        bool removed;
        lock (_clientsLock)
        {
            removed = _clients.Remove(session);
        }

        session.Close();

        if (removed)
        {
            Log($"Client #{session.Id} disconnected: {reason}");
            ClientDisconnected?.Invoke(session, reason);
        }
    }

    /// <summary>Closes the connection of one client (the other clients keep working).</summary>
    public void DisconnectClient(ClientSession session)
    {
        Log($"Disconnecting client #{session.Id} (requested by the administrator).");
        session.Close();
    }

    // ------------------------------------------------------------------ sending

    public async Task SendAsync(ClientSession session, NetMessage message, CancellationToken ct = default)
    {
        await session.WriteLock.WaitAsync(ct);
        try
        {
            await MessageFramer.WriteAsync(session.Stream, message, ct);
        }
        finally
        {
            session.WriteLock.Release();
        }
        Log($"Sent '{message.Type}' to client #{session.Id}.");
    }

    /// <summary>Sends the message to every connected client. Returns how many clients received it.</summary>
    public async Task<int> BroadcastAsync(NetMessage message, CancellationToken ct = default)
    {
        var sessions = GetClients();
        var sent = 0;

        var tasks = sessions.Select(async session =>
        {
            try
            {
                await SendAsync(session, message, ct);
                Interlocked.Increment(ref sent);
            }
            catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
            {
                Log($"Broadcast to client #{session.Id} failed: {ex.Message}");
            }
        });

        await Task.WhenAll(tasks);
        return sent;
    }
}
