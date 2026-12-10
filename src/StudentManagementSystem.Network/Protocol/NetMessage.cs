using System.Text.Json;

namespace StudentManagementSystem.Network.Protocol;

/// <summary>Message types exchanged between the student client and the administration server.</summary>
public static class MessageTypes
{
    // client -> server
    public const string Login = "Login";
    public const string Echo = "Echo";
    public const string GetMyEnrollments = "GetMyEnrollments";
    public const string GetAvailableCourses = "GetAvailableCourses";
    public const string GetTimetable = "GetTimetable";
    public const string EnrollRequest = "EnrollRequest";
    public const string StudentMessage = "StudentMessage";

    // server -> client
    public const string LoginResult = "LoginResult";
    public const string EchoReply = "EchoReply";
    public const string EnrollmentsResult = "EnrollmentsResult";
    public const string CoursesResult = "CoursesResult";
    public const string TimetableResult = "TimetableResult";
    public const string EnrollResult = "EnrollResult";
    public const string MessageAck = "MessageAck";
    public const string AdminMessage = "AdminMessage";       // direct message from the administration
    public const string Announcement = "Announcement";       // broadcast to every connected client
    public const string Notification = "Notification";       // status update for one client
    public const string Error = "Error";
    public const string ServerShutdown = "ServerShutdown";
}

/// <summary>One message. It is serialized to JSON, encoded as UTF-8 and sent with a 4-byte length prefix.</summary>
public class NetMessage
{
    public string Type { get; set; } = string.Empty;
    public string? From { get; set; }
    public string? Text { get; set; }
    public bool? Success { get; set; }
    public string? Json { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.Now;

    public static NetMessage Create(string type, string? text = null, bool? success = null, string? from = null)
    {
        return new NetMessage { Type = type, Text = text, Success = success, From = from };
    }

    public NetMessage WithData<T>(T data)
    {
        Json = JsonSerializer.Serialize(data);
        return this;
    }

    public T? GetData<T>()
    {
        return string.IsNullOrWhiteSpace(Json) ? default : JsonSerializer.Deserialize<T>(Json);
    }
}

public class LoginRequest
{
    public string StudentId { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class LoginResultData
{
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

public class EnrollRequestData
{
    public int CourseId { get; set; }
}
