using StudentManagementSystem.Network.Server;

namespace StudentManagementSystem.ServerApp;

/// <summary>
/// Business logic of the server: handles the requests that student clients send over TCP and answers them using
/// the same services / repositories / SQL Server database as the main application.
/// </summary>
public sealed class StudentRequestHandler
{
    private const int MaxLoginFailures = 5;

    private readonly IServiceProvider _provider;
    private readonly AsyncTcpServer _server;

    public StudentRequestHandler(IServiceProvider provider, AsyncTcpServer server)
    {
        _provider = provider;
        _server = server;
    }

    /// <summary>Raised (on a background thread) when a student sends a message to the administration.</summary>
    public event Action<ClientSession, string>? StudentMessageReceived;

    /// <summary>Raised (on a background thread) with a description of business activity.</summary>
    public event Action<string>? Activity;

    public async Task HandleAsync(ClientSession session, NetMessage message)
    {
        switch (message.Type)
        {
            case MessageTypes.Login:
                await LoginAsync(session, message);
                return;

            case MessageTypes.Echo:
                await ReplyAsync(session, NetMessage.Create(MessageTypes.EchoReply, "Echo: " + message.Text, true));
                return;
        }

        // Everything below needs a logged-in student.
        var studentId = session.User?.StudentDbId;
        if (session.User == null || studentId == null)
        {
            await ReplyAsync(session, NetMessage.Create(MessageTypes.Error, "Please log in first.", false));
            return;
        }

        switch (message.Type)
        {
            case MessageTypes.GetMyEnrollments:
            {
                var list = await WithStudentAsync(session, sp =>
                    sp.GetRequiredService<IEnrollmentService>().GetStudentEnrollmentsAsync(studentId.Value));
                await ReplyAsync(session, NetMessage.Create(MessageTypes.EnrollmentsResult, null, true).WithData(list));
                break;
            }

            case MessageTypes.GetAvailableCourses:
            {
                var list = await WithStudentAsync(session, sp =>
                    sp.GetRequiredService<IEnrollmentService>().GetAvailableCoursesAsync(studentId.Value));
                await ReplyAsync(session, NetMessage.Create(MessageTypes.CoursesResult, null, true).WithData(list));
                break;
            }

            case MessageTypes.GetTimetable:
            {
                var list = await WithStudentAsync(session, sp =>
                    sp.GetRequiredService<IScheduleService>().GetStudentTimetableAsync(studentId.Value));
                await ReplyAsync(session, NetMessage.Create(MessageTypes.TimetableResult, null, true).WithData(list));
                break;
            }

            case MessageTypes.EnrollRequest:
                await EnrollAsync(session, studentId.Value, message);
                break;

            case MessageTypes.StudentMessage:
                await ReceiveStudentMessageAsync(session, message);
                break;

            default:
                await ReplyAsync(session, NetMessage.Create(MessageTypes.Error, $"Unknown request '{message.Type}'.", false));
                break;
        }
    }

    private Task ReplyAsync(ClientSession session, NetMessage reply) => _server.SendAsync(session, reply);

    private async Task LoginAsync(ClientSession session, NetMessage message)
    {
        var request = message.GetData<LoginRequest>();
        if (request == null || string.IsNullOrWhiteSpace(request.StudentId) || string.IsNullOrEmpty(request.Password))
        {
            await ReplyAsync(session, NetMessage.Create(MessageTypes.LoginResult, "Student ID and password are required.", false));
            return;
        }

        using var scope = _provider.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var user = await users.FindForLoginAsync(request.StudentId.Trim(), AppRoles.Student);
        var valid = user != null && user.IsActive && user.StudentDbId.HasValue
                    && hasher.Verify(request.Password, user.PasswordHash);

        if (!valid || user == null)
        {
            var failures = session.RegisterLoginFailure();
            await ReplyAsync(session, NetMessage.Create(MessageTypes.LoginResult, "Invalid Student ID or password.", false));
            Activity?.Invoke($"Failed login attempt ({failures}) from client #{session.Id}.");

            if (failures >= MaxLoginFailures)
            {
                await ReplyAsync(session, NetMessage.Create(MessageTypes.Error, "Too many failed login attempts. You are being disconnected.", false));
                _server.DisconnectClient(session);
            }
            return;
        }

        session.ResetLoginFailures();
        session.User = new CurrentUserInfo
        {
            UserId = user.UserId,
            Username = user.Username,
            Role = AppRoles.Student,
            StudentDbId = user.StudentDbId,
            DisplayName = user.StudentName ?? user.Username
        };
        _server.NotifyClientUpdated(session);
        await users.UpdateLastLoginAsync(user.UserId);

        Activity?.Invoke($"Student {session.User.DisplayName} ({user.Username}) logged in on client #{session.Id}.");

        var result = NetMessage.Create(MessageTypes.LoginResult, $"Welcome, {session.User.DisplayName}!", true)
            .WithData(new LoginResultData { StudentId = user.Username, FullName = session.User.DisplayName });
        await ReplyAsync(session, result);
    }

    private async Task EnrollAsync(ClientSession session, int studentId, NetMessage message)
    {
        var request = message.GetData<EnrollRequestData>();
        if (request == null || request.CourseId <= 0)
        {
            await ReplyAsync(session, NetMessage.Create(MessageTypes.EnrollResult, "No course was selected.", false));
            return;
        }

        // The normal business rules (department, year, semester, duplicates...) are applied by EnrollmentService.
        var result = await WithStudentAsync(session, sp =>
            sp.GetRequiredService<IEnrollmentService>().EnrollAsync(studentId, request.CourseId));

        if (!result.Succeeded)
        {
            await ReplyAsync(session, NetMessage.Create(MessageTypes.EnrollResult, result.AllMessages, false));
            Activity?.Invoke($"Enrollment request of {session.DisplayName} for course #{request.CourseId} was rejected.");
            return;
        }

        Activity?.Invoke($"{session.DisplayName} enrolled in course #{request.CourseId} (via network request).");
        await ReplyAsync(session, NetMessage.Create(MessageTypes.EnrollResult, "Your enrollment was completed.", true));
        await ReplyAsync(session, NetMessage.Create(MessageTypes.Notification,
            $"Registrar office: your enrollment request was recorded at {DateTime.Now:HH:mm:ss}.", true, "Registrar"));
    }

    private async Task ReceiveStudentMessageAsync(ClientSession session, NetMessage message)
    {
        var text = (message.Text ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            await ReplyAsync(session, NetMessage.Create(MessageTypes.Error, "The message is empty.", false));
            return;
        }

        StudentMessageReceived?.Invoke(session, text);
        await ReplyAsync(session, NetMessage.Create(MessageTypes.MessageAck, "Your message was delivered to the administration.", true));
    }

    /// <summary>
    /// Creates a DI scope for one request and signs the client's student in for that scope only, so the normal
    /// service-level authorization (a student can only access his own data) applies to every network request.
    /// </summary>
    private async Task<T> WithStudentAsync<T>(ClientSession session, Func<IServiceProvider, Task<T>> work)
    {
        using var scope = _provider.CreateScope();
        var current = scope.ServiceProvider.GetRequiredService<ICurrentUserService>();
        current.SignIn(session.User!);
        return await work(scope.ServiceProvider);
    }
}
