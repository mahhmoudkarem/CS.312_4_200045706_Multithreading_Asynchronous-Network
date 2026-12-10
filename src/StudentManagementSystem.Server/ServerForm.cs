using System.ComponentModel;
using System.Net.Sockets;
using StudentManagementSystem.Network;

namespace StudentManagementSystem.ServerApp;

public class ServerForm : Form
{
    private sealed class ClientRow
    {
        [DisplayName("Client #")] public int Id { get; set; }
        [DisplayName("Student")] public string Student { get; set; } = string.Empty;
        [DisplayName("Remote address")] public string Address { get; set; } = string.Empty;
        [DisplayName("Connected at")] public string ConnectedAt { get; set; } = string.Empty;
        [DisplayName("Messages")] public int Messages { get; set; }
    }

    private readonly AsyncTcpServer _server = new();
    private readonly StudentRequestHandler _handler;

    private readonly NumericUpDown _port = new() { Minimum = 1, Maximum = 65535, Value = 5050, Font = Theme.Regular };
    private readonly Button _start = Ui.Btn("Start Server", ButtonKind.Success, 130);
    private readonly Button _stop = Ui.Btn("Stop Server", ButtonKind.Danger, 130);
    private readonly Label _status = Ui.Lbl("Server stopped", true, 11F, Theme.Error);
    private readonly Label _summary = Ui.Lbl(string.Empty, false, 9.5F, Theme.Muted);

    private readonly DataGridView _clients = Ui.NewGrid();
    private readonly BindingSource _clientsBinding = new();
    private readonly ListBox _inbox = new() { Font = Theme.Regular, Tag = "fill", HorizontalScrollbar = true, IntegralHeight = false };
    private readonly ListBox _log = new() { Font = new Font("Consolas", 9.5F), Tag = "fill", HorizontalScrollbar = true, IntegralHeight = false };

    private readonly TextBox _message = Ui.Txt(500);
    private readonly Button _broadcast = Ui.Btn("Broadcast to all", ButtonKind.Primary, 150);
    private readonly Button _sendSelected = Ui.Btn("Send to selected", ButtonKind.Secondary, 150);
    private readonly Button _disconnect = Ui.Btn("Disconnect selected", ButtonKind.Ghost, 170);

    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 1000 };
    private bool _closing;

    public ServerForm(IServiceProvider provider)
    {
        _handler = new StudentRequestHandler(provider, _server);
        _server.MessageHandler = _handler.HandleAsync;

        Text = "Student Management System - Administration Server";
        ClientSize = new Size(1180, 720);
        MinimumSize = new Size(1000, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = Theme.Regular;
        BackColor = Theme.Background;

        BuildLayout();
        WireServerEvents();
        UpdateUiState();
    }

    // ------------------------------------------------------------------ layout

    private void BuildLayout()
    {
        var title = Ui.Lbl("Administration Server", true, 20F);
        title.Margin = new Padding(0, 0, 0, 8);

        var controls = Ui.Toolbar(Ui.Field("Port", _port, 110), CenterButton(_start), CenterButton(_stop), _status);
        _status.Margin = new Padding(12, 26, 0, 0);

        _clients.DataSource = _clientsBinding;
        _inbox.IntegralHeight = false;

        var clientsTitle = Ui.Lbl("Connected clients", true, 12F);
        clientsTitle.Margin = new Padding(0, 0, 0, 4);
        var inboxTitle = Ui.Lbl("Messages from students", true, 12F);
        inboxTitle.Margin = new Padding(0, 10, 0, 4);
        var left = Ui.Page(clientsTitle, _clients, inboxTitle, _inbox);
        left.Padding = new Padding(0, 0, 10, 0);

        var logTitle = Ui.Lbl("Server log (network activity)", true, 12F);
        logTitle.Margin = new Padding(0, 0, 0, 4);
        var clearLog = Ui.Btn("Clear log", ButtonKind.Ghost, 100, 30);
        var right = Ui.Page(logTitle, _log, Ui.Toolbar(clearLog));
        right.Padding = new Padding(10, 0, 0, 0);
        clearLog.Click += (_, _) => _log.Items.Clear();

        var middle = new TableLayoutPanel { ColumnCount = 2, Tag = "fill", BackColor = Color.Transparent, Margin = new Padding(0) };
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        middle.RowCount = 1;
        middle.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        middle.Controls.Add(left, 0, 0);
        middle.Controls.Add(right, 1, 0);

        _message.Width = 440;
        var messageRow = Ui.Toolbar(Ui.Field("Message / announcement", _message, 460), CenterButton(_broadcast), CenterButton(_sendSelected), CenterButton(_disconnect));

        _summary.Margin = new Padding(0, 4, 0, 0);

        Controls.Add(Ui.Page(title, controls, _summary, middle, messageRow));

        _start.Click += (_, _) => StartServer();
        _stop.Click += async (_, _) => await StopServerAsync();
        _broadcast.Click += async (_, _) => await BroadcastAsync();
        _sendSelected.Click += async (_, _) => await SendToSelectedAsync();
        _disconnect.Click += (_, _) => DisconnectSelected();
        _refreshTimer.Tick += (_, _) => RefreshClients();
        FormClosing += OnFormClosing;
    }

    private static Control CenterButton(Button button)
    {
        var panel = new Panel { Width = button.Width + 12, Height = 64, Margin = new Padding(6, 0, 0, 0) };
        button.Location = new Point(0, 24);
        panel.Controls.Add(button);
        return panel;
    }

    // ------------------------------------------------------------------ server events (raised on background threads)

    private void WireServerEvents()
    {
        // Every handler marshals to the UI thread (UiThread.Post = InvokeRequired + BeginInvoke).
        _server.LogMessage += text => UiThread.Post(this, () => AppendLog(text));
        _server.ClientConnected += _ => UiThread.Post(this, RefreshClients);
        _server.ClientDisconnected += (_, _) => UiThread.Post(this, RefreshClients);
        _server.ClientUpdated += _ => UiThread.Post(this, RefreshClients);

        _handler.Activity += text => UiThread.Post(this, () => AppendLog(text));
        _handler.StudentMessageReceived += (session, text) => UiThread.Post(this, () =>
        {
            _inbox.Items.Add($"[{DateTime.Now:HH:mm:ss}] #{session.Id} {session.DisplayName}: {text}");
            _inbox.TopIndex = _inbox.Items.Count - 1;
            AppendLog($"Message from client #{session.Id} ({session.DisplayName}): {text}");
        });
    }

    private void AppendLog(string text)
    {
        _log.Items.Add($"[{DateTime.Now:HH:mm:ss}] {text}");
        if (_log.Items.Count > 1000)
            _log.Items.RemoveAt(0);
        _log.TopIndex = _log.Items.Count - 1;
    }

    // ------------------------------------------------------------------ start / stop

    private void StartServer()
    {
        if (_server.IsRunning)
        {
            MessageBox.Show(this, "The server is already running.", "Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (!NetworkValidator.TryParsePort(_port.Value.ToString(), out var port, out var error))
        {
            MessageBox.Show(this, error, "Invalid port", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _server.Start(port);
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            AppendLog($"Cannot start: port {port} is already in use.");
            MessageBox.Show(this, $"Port {port} is already in use by another program. Choose another port.", "Port in use",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (SocketException ex)
        {
            AppendLog($"Network error while starting the server: {ex.Message}");
            MessageBox.Show(this, "The server could not start: " + ex.Message, "Network error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        _refreshTimer.Start();
        UpdateUiState();
    }

    private async Task StopServerAsync()
    {
        if (!_server.IsRunning)
            return;

        _stop.Enabled = false;
        _status.Text = "Stopping...";
        try
        {
            await _server.StopAsync();
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            AppendLog($"Error while stopping the server: {ex.Message}");
        }
        finally
        {
            _refreshTimer.Stop();
            RefreshClients();
            UpdateUiState();
        }
    }

    private async void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_closing || !_server.IsRunning)
            return;

        // Do not leave connections or background tasks running: stop the server first, then close the window.
        e.Cancel = true;
        _closing = true;
        await StopServerAsync();
        Close();
    }

    // ------------------------------------------------------------------ actions

    private async Task BroadcastAsync()
    {
        if (!ValidateMessage(requireClients: true))
            return;

        var text = _message.Text.Trim();
        var sent = await _server.BroadcastAsync(NetMessage.Create(MessageTypes.Announcement, text, true, "Administration"));
        AppendLog($"Announcement delivered to {sent} client(s): {text}");
        _message.Clear();
    }

    private async Task SendToSelectedAsync()
    {
        if (!ValidateMessage(requireClients: true))
            return;

        var session = SelectedSession();
        if (session == null)
        {
            MessageBox.Show(this, "Select a client in the list first.", "Send to client", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            await _server.SendAsync(session, NetMessage.Create(MessageTypes.AdminMessage, _message.Text.Trim(), true, "Administration"));
            _message.Clear();
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
            AppendLog($"Could not send to client #{session.Id}: {ex.Message}");
        }
    }

    private void DisconnectSelected()
    {
        var session = SelectedSession();
        if (session == null)
        {
            MessageBox.Show(this, "Select a client in the list first.", "Disconnect client", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        _server.DisconnectClient(session);
    }

    private bool ValidateMessage(bool requireClients)
    {
        if (!_server.IsRunning)
        {
            MessageBox.Show(this, "Start the server first.", "Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }

        if (string.IsNullOrWhiteSpace(_message.Text))
        {
            MessageBox.Show(this, "Type a message first.", "Empty message", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        if (requireClients && _server.ClientCount == 0)
        {
            MessageBox.Show(this, "No client is connected.", "Server", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        return true;
    }

    private ClientSession? SelectedSession()
    {
        if (_clients.CurrentRow?.DataBoundItem is not ClientRow row)
            return null;
        return _server.GetClients().FirstOrDefault(c => c.Id == row.Id);
    }

    // ------------------------------------------------------------------ view state

    private void RefreshClients()
    {
        var selectedId = (_clients.CurrentRow?.DataBoundItem as ClientRow)?.Id;

        var rows = _server.GetClients().Select(c => new ClientRow
        {
            Id = c.Id,
            Student = c.DisplayName,
            Address = c.RemoteEndPoint?.ToString() ?? string.Empty,
            ConnectedAt = c.ConnectedAt.ToString("HH:mm:ss"),
            Messages = c.MessagesReceived
        }).ToList();

        _clientsBinding.DataSource = rows;

        if (selectedId.HasValue)
        {
            foreach (DataGridViewRow gridRow in _clients.Rows)
            {
                if (gridRow.DataBoundItem is ClientRow row && row.Id == selectedId.Value)
                {
                    _clients.CurrentCell = gridRow.Cells[0];
                    break;
                }
            }
        }

        _summary.Text = _server.IsRunning
            ? $"Listening on port {_server.Port}  |  Connected clients: {rows.Count}  |  Clients on the same PC use 127.0.0.1"
            : "The server is not running.";
    }

    private void UpdateUiState()
    {
        var running = _server.IsRunning;
        _start.Enabled = !running;
        _stop.Enabled = running;
        _port.Enabled = !running;
        _broadcast.Enabled = running;
        _sendSelected.Enabled = running;
        _disconnect.Enabled = running;
        _status.Text = running ? $"Listening on port {_server.Port}" : "Server stopped";
        _status.ForeColor = running ? Theme.Success : Theme.Error;
        RefreshClients();
    }
}
