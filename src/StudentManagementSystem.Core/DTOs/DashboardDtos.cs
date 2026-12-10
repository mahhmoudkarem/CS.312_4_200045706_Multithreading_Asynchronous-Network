using System.ComponentModel;

namespace StudentManagementSystem.Core.DTOs;

public class AdminDashboardDto
{
    public int TotalStudents { get; set; }
    public int ActiveStudents { get; set; }
    public int TotalDepartments { get; set; }
    public int TotalCourses { get; set; }
    public int TotalEnrollments { get; set; }
    public List<ChartItem> StudentsByDepartment { get; set; } = new();
    public List<ChartItem> StudentsByYear { get; set; } = new();
    public List<StudentListDto> RecentRegistrations { get; set; } = new();
}

public class UpcomingClassDto
{
    public string When { get; set; } = string.Empty;
    public string Time { get; set; } = string.Empty;
    public string Course { get; set; } = string.Empty;
    public string Room { get; set; } = string.Empty;
    public string Instructor { get; set; } = string.Empty;
}

public class StudentDashboardDto
{
    public StudentDetailsDto Profile { get; set; } = new();
    public int EnrolledCourses { get; set; }
    public int TotalCreditHours { get; set; }
    public decimal? AverageGrade { get; set; }
    public List<UpcomingClassDto> UpcomingClasses { get; set; } = new();
    public List<ScheduleDto> Timetable { get; set; } = new();
}
