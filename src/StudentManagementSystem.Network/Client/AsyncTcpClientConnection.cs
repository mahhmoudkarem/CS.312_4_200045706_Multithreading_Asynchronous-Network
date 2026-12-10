using System.Net.Sockets;
using StudentManagementSystem.Network.Protocol;

namespace StudentManagementSystem.Network.Client;

/// <summary>
/// Asynchronous TCP client (TcpClient + ConnectAsync + NetworkStream). A background receive loop raises
/// MessageReceived for every incoming message. Events are raised on background threads.
/// </summary>
public sealed class AsyncTcpClientConnection
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private TcpClient? _tcp;
    private NetworkStream? _stream;
    private CancellationTokenSource? _cts;
    private Task? _receiveTask;
    private int _connected;
    private string? _userReason;

    public bool IsConnected => Volatile.Read(ref _connected) == 1;

    public event Action<NetMessage>? MessageReceived;
    public event Action<string>? Disconnected;

    public async Task ConnectAsync(string host, int port, TimeSpan timeout, CancellationToken ct = default)
    {
        if (IsConnected)
            throw new InvalidOperationException("The client is already connected.");

        var tcp = new TcpClient();
        try
        {
            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutSource.CancelAfter(timeout);
            await tcp.ConnectAsync(host, port, timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            tcp.Dispose();
            throw new TimeoutException($"The connection attempt to {host}:{port} timed out.");
        }
        catch
        {
            tcp.Dispose();
            throw;
        }

        _tcp = tcp;
        _stream = tcp.GetStream();
        _cts = new CancellationTokenSource();
        _userReason = null;
        Interlocked.Exchange(ref _connected, 1);

        var token = _cts.Token;
        var stream = _stream;
        _receiveTask = Task.Run(() => ReceiveLoopAsync(stream, token));
    }

    private async Task ReceiveLoopAsync(NetworkStream stream, CancellationToken ct)
    {
        var reason = "The server closed the connection.";
        try
        {
            while (true)
            {
                var message = await MessageFramer.ReadAsync(stream, ct);
                if (message == null)
                    break;

                MessageReceived?.Invoke(message);

                if (message.Type == MessageTypes.ServerShutdown)
                {
                    reason = "The server is shutting down.";
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            reason = _userReason ?? "Disconnected.";
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            reason = _userReason ?? $"Connection lost ({ex.Message}).";
        }
        catch (InvalidDataException ex)
        {
            reason = $"Invalid data received from the server: {ex.Message}";
        }
        finally
        {
            Cleanup(reason);
        }
    }

    private void Cleanup(string reason)
    {
        // Only the first caller raises the event (receive loop or user disconnect).
        if (Interlocked.Exchange(ref _connected, 0) == 0)
            return;

        _stream?.Close();
        _tcp?.Close();
        Disconnected?.Invoke(reason);
    }

    public async Task SendAsync(NetMessage message, CancellationToken ct = default)
    {
        var stream = _stream;
        if (!IsConnected || stream == null)
            throw new InvalidOperationException("Not connected to a server.");

        await _writeLock.WaitAsync(ct);
        try
        {
            await MessageFramer.WriteAsync(stream, message, ct);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task DisconnectAsync()
    {
        if (!IsConnected)
            return;

        _userReason = "You disconnected from the server.";
        _cts?.Cancel();
        _stream?.Close();

        if (_receiveTask != null)
        {
            try
            {
                await _receiveTask.WaitAsync(TimeSpan.FromSeconds(2));
            }
            catch (TimeoutException)
            {
                Cleanup(_userReason);
            }
        }

        _cts?.Dispose();
        _cts = null;
    }
}
