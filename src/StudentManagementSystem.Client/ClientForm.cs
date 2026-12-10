using System.Net.Sockets;

namespace StudentManagementSystem.ClientApp;

public class ClientForm : Form
{
    private readonly AsyncTcpClientConnection _connection = new();

    private readonly TextBox _address = Ui.Txt(100);
    private readonly TextBox _port = Ui.Txt(5);
    private readonly Button _connect = Ui.Btn("Connect", ButtonKind.Success, 120);
    private readonly Button _disconnect = Ui.Btn("Disconnect", ButtonKind.Danger, 120);
    private readonly Label _status = Ui.Lbl("Disconnected", true, 11F, Theme.Error);

    private readonly TextBox _studentId = Ui.Txt(20);
    private readonly TextBox _password = Ui.Txt(64, true);
    private readonly Button _login = Ui.Btn("Login", ButtonKind.Primary, 110);
    private readonly Label _loginStatus = Ui.Lbl("Not logged in", false, 10F, Theme.Muted);

    private readonly TabControl _tabs = new() { Font = Theme.Regular, Tag = "fill" };
    private readonly DataGridView _enrollments = Ui.NewGrid();
    private readonly DataGridView _courses = Ui.NewGrid();
    private readonly WeeklyTimetableGrid _timetable = new();
    private readonly Button _refreshEnrollments = Ui.Btn("Refresh", ButtonKind.Secondary, 100, 32);
    private readonly Button _refreshCourses = Ui.Btn("Refresh", ButtonKind.Secondary, 100, 32);
    private readonly Button _enroll = Ui.Btn("Send enrollment request", ButtonKind.Success, 210, 32);
    private readonly Button _refreshTimetable = Ui.Btn("Refresh", ButtonKind.Secondary, 100, 32);

    private readonly TextBox _message = Ui.Txt(500);
    private readonly Button _sendMessage = Ui.Btn("Send to administration", ButtonKind.Primary, 200, 34);
    private readonly Button _echo = Ui.Btn("Echo test", ButtonKind.Ghost, 110, 34);
    private readonly ListBox _inbox = new() { Font = Theme.Regular, HorizontalScrollbar = true, IntegralHeight = false };

    private readonly ListBox _log = new() { Font = new Font("Consolas", 9.5F), HorizontalScrollbar = true, IntegralHeight = false };

    private CancellationTokenSource? _connectCts;
    private bool _connecting;
    private bool _loggedIn; 
    private bool _closing;

    public ClientForm()
    {
        Text = "Student Management System - Student Client";
        ClientSize = new Size(1100, 760);
        MinimumSize = new Size(960, 680);
        StartPosition = FormStartPosition.CenterScreen;
        Font = Theme.Regular;
        BackColor = Theme.Background;

        _address.Text = "127.0.0.1";
        _port.Text = "5050";
        Ui.DigitsOnly(_port);

        BuildLayout();
        WireEvents();
        UpdateUiState();
    }

    // ------------------------------------------------------------------ layout

    private static Control CenterButton(Button button)
    {
        var panel = new Panel { Width = button.Width + 12, Height = 64, Margin = new Padding(6, 0, 0, 0) };
        button.Location = new Point(0, 24);
        panel.Controls.Add(button);
        return panel;
    }

    private void BuildLayout()
    {
        var title = Ui.Lbl("Student Client", true, 20F);
        title.Margin = new Padding(0, 0, 0, 6);

        _status.Margin = new Padding(12, 26, 0, 0);
        var connectionRow = Ui.Toolbar(
            Ui.Field("Server address", _address, 220),
            Ui.Field("Port", _port, 100),
            CenterButton(_connect), CenterButton(_disconnect), _status);

        _loginStatus.Margin = new Padding(12, 26, 0, 0);
        var loginRow = Ui.Toolbar(
            Ui.Field("Student ID", _studentId, 200),
            Ui.Field("Password", _password, 200),
            CenterButton(_login), _loginStatus);

        BuildTabs();

        var logTitle = Ui.Lbl("Communication log", true, 11F);
        logTitle.Margin = new Padding(0, 8, 0, 4);
        _log.Height = 150;

        Controls.Add(Ui.Page(title, connectionRow, loginRow, _tabs, logTitle, _log));
    }

    private void BuildTabs()
    {
        var coursesTab = new TabPage("My enrollments") { BackColor = Theme.Background };
        coursesTab.Controls.Add(Ui.Page(Ui.Toolbar(_refreshEnrollments), _enrollments));

        var availableTab = new TabPage("Available courses") { BackColor = Theme.Background };
        availableTab.Controls.Add(Ui.Page(Ui.Toolbar(_refreshCourses, _enroll), _courses));

        var timetableTab = new TabPage("Timetable") { BackColor = Theme.Background };
        timetableTab.Controls.Add(Ui.Page(Ui.Toolbar(_refreshTimetable), _timetable));

        _timetable.Tag = "fill";
        var inboxTitle = Ui.Lbl("Messages, notifications and announcements", true, 11F);
        inboxTitle.Margin = new Padding(0, 8, 0, 4);
        _inbox.Tag = "fill";
        var messagesTab = new TabPage("Messages") { BackColor = Theme.Background };
        messagesTab.Controls.Add(Ui.Page(
            Ui.Toolbar(Ui.Field("Message", _message, 520), CenterButton(_sendMessage), CenterButton(_echo)),
            inboxTitle,
            _inbox));

        _tabs.TabPages.AddRange(new[] { coursesTab, availableTab, timetableTab, messagesTab });
    }

    // ------------------------------------------------------------------ events

    private void WireEvents()
    {
        // Events of the connection are raised on background threads: marshal to the UI thread first.
        _connection.MessageReceived += message => UiThread.Post(this, () => OnMessage(message));
        _connection.Disconnected += reason => UiThread.Post(this, () => OnDisconnected(reason));

        _connect.Click += async (_, _) => await ConnectAsync();
        _disconnect.Click += async (_, _) => await DisconnectAsync();
        _login.Click += async (_, _) => await LoginAsync();
        _refreshEnrollments.Click += async (_, _) => await RequestAsync(MessageTypes.GetMyEnrollments);
        _refreshCourses.Click += async (_, _) => await RequestAsync(MessageTypes.GetAvailableCourses);
        _refreshTimetable.Click += async (_, _) => await RequestAsync(MessageTypes.GetTimetable);
        _enroll.Click += async (_, _) => await EnrollAsync();
        _sendMessage.Click += async (_, _) => await SendStudentMessageAsync();
        _echo.Click += async (_, _) => await EchoAsync();
        FormClosing += OnFormClosing;
        AcceptButton = _connect;
    }

    private async void OnFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (_closing || !_connection.IsConnected)
        {
            _connectCts?.Cancel();
            return;
        }

        // Close the connection before the window closes (no connection is left open).
        e.Cancel = true;
        _closing = true;
        await _connection.DisconnectAsync();
        Close();
    }

    // ------------------------------------------------------------------ connect / disconnect

    private async Task ConnectAsync()
    {
        if (_connection.IsConnected || _connecting)
        {
            Warn("The client is already connected.");
            return;
        }

        if (!NetworkValidator.TryValidateHost(_address.Text, out var addressError))
        {
            Warn(addressError);
            _address.Focus();
            return;
        }

        if (!NetworkValidator.TryParsePort(_port.Text, out var port, out var portError))
        {
            Warn(portError);
            _port.Focus();
            return;
        }

        var host = _address.Text.Trim();
        _connecting = true;
        _connectCts = new CancellationTokenSource();
        _status.Text = "Connecting...";
        _status.ForeColor = Theme.Warning;
        UpdateUiState();
        AppendLog($"Connecting to {host}:{port} ...");

        try
        {
            await _connection.ConnectAsync(host, port, TimeSpan.FromSeconds(5), _connectCts.Token);
            AppendLog($"Connected to {host}:{port}.");
        }
        catch (OperationCanceledException)
        {
            AppendLog("Connection attempt cancelled.");
        }
        catch (TimeoutException ex)
        {
            AppendLog("Connection failed: " + ex.Message);
            Warn("The server did not answer in time. Check the address and the port, and make sure the server is running.");
        }
        catch (SocketException ex)
        {
            AppendLog($"Connection failed: {ex.Message}");
            Warn(DescribeSocketError(ex, host, port));
        }
        finally
        {
            _connecting = false;
            _connectCts?.Dispose();
            _connectCts = null;
            UpdateUiState();
        }
    }

    private static string DescribeSocketError(SocketException ex, string host, int port)
    {
        return ex.SocketErrorCode switch
        {
            SocketError.ConnectionRefused => $"The connection was refused. The server is not running on {host}:{port} or the port is wrong.",
            SocketError.HostNotFound or SocketError.TryAgain => $"The server address '{host}' could not be found.",
            SocketError.TimedOut => "The connection attempt timed out.",
            SocketError.NetworkUnreachable or SocketError.HostUnreachable => "The server cannot be reached from this network.",
            _ => "A network error occurred: " + ex.Message
        };
    }

    private async Task DisconnectAsync()
    {
        if (_connecting)
        {
            _connectCts?.Cancel();   // the Disconnect button cancels a pending connection attempt
            return;
        }

        await _connection.DisconnectAsync();
    }

    private void OnDisconnected(string reason)
    {
        _loggedIn = false;
        _studentId.Enabled = true;
        _loginStatus.Text = "Not logged in";
        _loginStatus.ForeColor = Theme.Muted;
        _enrollments.DataSource = null;
        _courses.DataSource = null;
        _timetable.LoadSchedules(Array.Empty<ScheduleDto>());
        AppendLog("Disconnected: " + reason);
        UpdateUiState();
    }

    // ------------------------------------------------------------------ requests

    private async Task LoginAsync()
    {
        if (!RequireConnection())
            return;

        if (string.IsNullOrWhiteSpace(_studentId.Text) || string.IsNullOrEmpty(_password.Text))
        {
            Warn("Enter your Student ID and password.");
            return;
        }

        var request = new LoginRequest { StudentId = _studentId.Text.Trim(), Password = _password.Text };
        await SendAsync(NetMessage.Create(MessageTypes.Login).WithData(request));
    }

    private async Task RequestAsync(string type)
    {
        if (!RequireConnection() || !RequireLogin())
            return;
        await SendAsync(NetMessage.Create(type));
    }

    private async Task EnrollAsync()
    {
        if (!RequireConnection() || !RequireLogin())
            return;

        if (_courses.CurrentRow?.DataBoundItem is not CourseDto course)
        {
            Warn("Select a course in the list first.");
            return;
        }

        await SendAsync(NetMessage.Create(MessageTypes.EnrollRequest, $"{course.CourseCode} - {course.CourseName}")
            .WithData(new EnrollRequestData { CourseId = course.Id }));
    }

    private async Task SendStudentMessageAsync()
    {
        if (!RequireConnection() || !RequireLogin())
            return;

        if (string.IsNullOrWhiteSpace(_message.Text))
        {
            Warn("Type a message first.");
            return;
        }

        await SendAsync(NetMessage.Create(MessageTypes.StudentMessage, _message.Text.Trim()));
        _message.Clear();
    }

    private async Task EchoAsync()
    {
        if (!RequireConnection())
            return;

        var text = string.IsNullOrWhiteSpace(_message.Text) ? "Hello server" : _message.Text.Trim();
        await SendAsync(NetMessage.Create(MessageTypes.Echo, text));
    }

    private async Task SendAsync(NetMessage message)
    {
        try
        {
            await _connection.SendAsync(message);
            AppendLog($"Sent: {message.Type}");
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            AppendLog($"Sending failed: {ex.Message}");
            Warn("The message could not be sent: " + ex.Message);
        }
    }

    // ------------------------------------------------------------------ incoming messages (already on the UI thread)

    private void OnMessage(NetMessage message)
    {
        AppendLog($"Received: {message.Type}");

        switch (message.Type)
        {
            case MessageTypes.LoginResult:
                OnLoginResult(message);
                break;

            case MessageTypes.EnrollmentsResult:
                Ui.Bind(_enrollments, message.GetData<List<EnrollmentDto>>() ?? new List<EnrollmentDto>());
                foreach (var name in new[] { "StudentCode", "StudentName" })
                {
                    if (_enrollments.Columns.Contains(name))
                        _enrollments.Columns[name]!.Visible = false;
                }
                break;

            case MessageTypes.CoursesResult:
                Ui.Bind(_courses, message.GetData<List<CourseDto>>() ?? new List<CourseDto>());
                if (_courses.Columns.Contains("EnrolledCount"))
                    _courses.Columns["EnrolledCount"]!.Visible = false;
                break;

            case MessageTypes.TimetableResult:
                _timetable.LoadSchedules(message.GetData<List<ScheduleDto>>() ?? new List<ScheduleDto>());
                break;

            case MessageTypes.EnrollResult:
                AddInbox("Enrollment", message.Text);
                MessageBox.Show(this, message.Text ?? string.Empty, "Enrollment request",
                    MessageBoxButtons.OK, message.Success == true ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                if (message.Success == true)
                {
                    _ = RequestAsync(MessageTypes.GetAvailableCourses);
                    _ = RequestAsync(MessageTypes.GetMyEnrollments);
                    _ = RequestAsync(MessageTypes.GetTimetable);
                }
                break;

            case MessageTypes.EchoReply:
                AddInbox("Echo", message.Text);
                break;

            case MessageTypes.MessageAck:
                AddInbox("Server", message.Text);
                break;

            case MessageTypes.AdminMessage:
                AddInbox("Administration (private)", message.Text);
                break;

            case MessageTypes.Announcement:
                AddInbox("ANNOUNCEMENT", message.Text);
                break;

            case MessageTypes.Notification:
                AddInbox(message.From ?? "Notification", message.Text);
                break;

            case MessageTypes.ServerShutdown:
                AddInbox("Server", message.Text);
                break;

            case MessageTypes.Error:
                AddInbox("Error", message.Text);
                break;
        }
    }

    private void OnLoginResult(NetMessage message)
    {
        if (message.Success != true)
        {
            _loginStatus.Text = "Login failed";
            _loginStatus.ForeColor = Theme.Error;
            Warn(message.Text ?? "Login failed.");
            return;
        }

        var data = message.GetData<LoginResultData>();
        _loggedIn = true;
        _loginStatus.Text = $"Logged in as {data?.FullName} ({data?.StudentId})";
        _loginStatus.ForeColor = Theme.Success;
        _password.Clear();
        UpdateUiState();

        // Load the student's data over the same connection (no new connection per request).
        _ = RequestAsync(MessageTypes.GetMyEnrollments);
        _ = RequestAsync(MessageTypes.GetAvailableCourses);
        _ = RequestAsync(MessageTypes.GetTimetable);
    }

    // ------------------------------------------------------------------ helpers

    private bool RequireConnection()
    {
        if (_connection.IsConnected)
            return true;
        Warn("You are not connected to a server. Connect first.");
        return false;
    }

    private bool RequireLogin()
    {
        if (_loggedIn)
            return true;
        Warn("Log in with your Student ID first.");
        return false;
    }

    private void Warn(string text) =>
        MessageBox.Show(this, text, "Student Client", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void AppendLog(string text)
    {
        _log.Items.Add($"[{DateTime.Now:HH:mm:ss}] {text}");
        if (_log.Items.Count > 500)
            _log.Items.RemoveAt(0);
        _log.TopIndex = _log.Items.Count - 1;
    }

    private void AddInbox(string from, string? text)
    {
        _inbox.Items.Add($"[{DateTime.Now:HH:mm:ss}] {from}: {text}");
        _inbox.TopIndex = _inbox.Items.Count - 1;
    }

    private void UpdateUiState()
    {
        var connected = _connection.IsConnected;

        _address.Enabled = !connected && !_connecting;
        _port.Enabled = !connected && !_connecting;
        _connect.Enabled = !connected && !_connecting;
        _disconnect.Enabled = connected || _connecting;
        _disconnect.Text = _connecting ? "Cancel" : "Disconnect";

        _studentId.Enabled = connected && !_loggedIn;
        _password.Enabled = connected && !_loggedIn;
        _login.Enabled = connected && !_loggedIn;

        _tabs.Enabled = connected && _loggedIn;
        _echo.Enabled = connected;
        _sendMessage.Enabled = connected && _loggedIn;

        if (_connecting)
        {
            _status.Text = "Connecting...";
            _status.ForeColor = Theme.Warning;
        }
        else if (connected)
        {
            _status.Text = $"Connected to {_address.Text.Trim()}:{_port.Text.Trim()}";
            _status.ForeColor = Theme.Success;
        }
        else
        {
            _status.Text = "Disconnected";
            _status.ForeColor = Theme.Error;
        }
    }
}
