namespace StudentManagementSystem.Services.DashboardServices;

public sealed class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboard;
    private readonly IScheduleService _schedules;
    private readonly IStudentService _studentService;
    private readonly ICurrentUserService _current;

    public DashboardService(
        IDashboardRepository dashboard,
        IScheduleService schedules,
        IStudentService studentService,
        ICurrentUserService current)
    {
        _dashboard = dashboard;
        _schedules = schedules;
        _studentService = studentService;
        _current = current;
    }

    public async Task<AdminDashboardDto> GetAdminDashboardAsync(CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        // Every number comes from SQL queries (COUNT / GROUP BY) - nothing is hardcoded.
        var counts = await _dashboard.GetCountsAsync(ct);

        return new AdminDashboardDto
        {
            TotalStudents = counts.TotalStudents,
            ActiveStudents = counts.ActiveStudents,
            TotalDepartments = counts.TotalDepartments,
            TotalCourses = counts.TotalCourses,
            TotalEnrollments = counts.TotalEnrollments,
            StudentsByDepartment = await _dashboard.GetStudentsByDepartmentAsync(ct),
            StudentsByYear = await _dashboard.GetStudentsByYearAsync(ct),
            RecentRegistrations = await _dashboard.GetRecentRegistrationsAsync(8, ct)
        };
    }

    public async Task<StudentDashboardDto?> GetStudentDashboardAsync(CancellationToken ct = default)
    {
        if (!_current.IsStudent || _current.StudentDbId == null)
            throw new UnauthorizedAccessException("Only students can open the student dashboard.");

        var studentId = _current.StudentDbId.Value;
        var profile = await _studentService.GetMyProfileAsync(ct);
        if (profile == null)
            return null;

        var enrollments = await _dashboard.GetEnrollmentSummaryAsync(studentId, ct);
        var active = enrollments.Where(e => e.Status == EnrollmentStatus.Enrolled).ToList();
        var grades = enrollments.Where(e => e.Grade.HasValue).Select(e => e.Grade!.Value).ToList();

        var timetable = (await _schedules.GetStudentTimetableAsync(studentId, ct)).ToList();

        return new StudentDashboardDto
        {
            Profile = profile,
            EnrolledCourses = active.Count,
            TotalCreditHours = active.Sum(e => e.CreditHours),
            AverageGrade = grades.Count > 0 ? Math.Round(grades.Average(), 2) : null,
            Timetable = timetable,
            UpcomingClasses = BuildUpcoming(timetable, DateTime.Now)
        };
    }

    private static List<UpcomingClassDto> BuildUpcoming(List<ScheduleDto> timetable, DateTime now)
    {
        return timetable
            .Select(s => new { Schedule = s, Next = NextOccurrence(now, s.Day, s.StartTime) })
            .OrderBy(x => x.Next)
            .Take(5)
            .Select(x => new UpcomingClassDto
            {
                When = DescribeDay(now, x.Next),
                Time = x.Schedule.Time,
                Course = x.Schedule.CourseCode + " - " + x.Schedule.CourseName,
                Room = x.Schedule.Room,
                Instructor = x.Schedule.Instructor
            })
            .ToList();
    }

    private static DateTime NextOccurrence(DateTime now, DayOfWeek day, TimeSpan start)
    {
        var daysAhead = ((int)day - (int)now.DayOfWeek + 7) % 7;
        var candidate = now.Date.AddDays(daysAhead) + start;
        if (candidate < now)
            candidate = candidate.AddDays(7);
        return candidate;
    }

    private static string DescribeDay(DateTime now, DateTime next)
    {
        var diff = (next.Date - now.Date).Days;
        if (diff == 0) return "Today";
        if (diff == 1) return "Tomorrow";
        return next.DayOfWeek.ToString();
    }
}
