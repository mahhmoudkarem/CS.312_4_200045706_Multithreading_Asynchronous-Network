namespace StudentManagementSystem.Network;

/// <summary>Input validation shared by the client and server windows.</summary>
public static class NetworkValidator
{
    public static bool TryValidateHost(string? host, out string error)
    {
        host = host?.Trim();
        if (string.IsNullOrEmpty(host))
        {
            error = "The server address is empty. Enter an IP address (for example 127.0.0.1) or a host name.";
            return false;
        }

        if (host.Contains(' ') || Uri.CheckHostName(host) == UriHostNameType.Unknown)
        {
            error = $"'{host}' is not a valid IP address or host name.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static bool TryParsePort(string? text, out int port, out string error)
    {
        port = 0;
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "The port number is empty.";
            return false;
        }

        if (!int.TryParse(text.Trim(), out port) || port < 1 || port > 65535)
        {
            error = "The port must be a number between 1 and 65535.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
