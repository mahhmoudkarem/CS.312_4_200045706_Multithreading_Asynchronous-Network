using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace StudentManagementSystem.Network.Protocol;

/// <summary>
/// TCP is a byte stream without message boundaries, so every message is framed:
/// [4 bytes: payload length, big endian][payload: UTF-8 JSON of a NetMessage].
/// </summary>
public static class MessageFramer
{
    public const int MaxMessageBytes = 1024 * 1024; // 1 MB safety limit

    public static async Task WriteAsync(NetworkStream stream, NetMessage message, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(message);
        var payload = Encoding.UTF8.GetBytes(json);
        if (payload.Length > MaxMessageBytes)
            throw new InvalidDataException("The message is too large to send.");

        // One single write per message (header + payload) so frames can never interleave.
        var frame = new byte[4 + payload.Length];
        BinaryPrimitives.WriteInt32BigEndian(frame, payload.Length);
        payload.CopyTo(frame.AsSpan(4));

        await stream.WriteAsync(frame, ct);
        await stream.FlushAsync(ct);
    }

    /// <summary>Returns null when the remote side closed the connection cleanly between two messages.</summary>
    public static async Task<NetMessage?> ReadAsync(NetworkStream stream, CancellationToken ct)
    {
        var header = new byte[4];
        if (!await ReadExactAsync(stream, header, ct))
            return null;

        var length = BinaryPrimitives.ReadInt32BigEndian(header);
        if (length <= 0 || length > MaxMessageBytes)
            throw new InvalidDataException($"Invalid message length received ({length}).");

        var payload = new byte[length];
        if (!await ReadExactAsync(stream, payload, ct))
            throw new IOException("The connection was closed while a message was being received.");

        try
        {
            var json = Encoding.UTF8.GetString(payload);
            return JsonSerializer.Deserialize<NetMessage>(json)
                   ?? throw new InvalidDataException("An empty message was received.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("A malformed message was received.", ex);
        }
    }

    /// <summary>Reads exactly buffer.Length bytes (ReadAsync may return fewer bytes than requested).</summary>
    private static async Task<bool> ReadExactAsync(NetworkStream stream, byte[] buffer, CancellationToken ct)
    {
        var read = 0;
        while (read < buffer.Length)
        {
            var count = await stream.ReadAsync(buffer.AsMemory(read, buffer.Length - read), ct);
            if (count == 0)
            {
                if (read == 0)
                    return false;
                throw new IOException("The connection was closed in the middle of a message.");
            }
            read += count;
        }
        return true;
    }
}
