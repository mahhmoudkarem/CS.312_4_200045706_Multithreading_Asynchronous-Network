using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.DTOs;

/// <summary>A full row of the Students table (plus the faculty / department names).</summary>
public class StudentRecord
{
    public int Id { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int FacultyId { get; set; }
    public string FacultyName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int AcademicYear { get; set; }
    public DateTime EnrollmentDate { get; set; }
    public StudentStatus Status { get; set; }
    public int UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class UserAuthRecord
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public int? StudentDbId { get; set; }
    public string? StudentName { get; set; }
}

public class CourseRecord
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CreditHours { get; set; }
    public int DepartmentId { get; set; }
    public int AcademicYear { get; set; }
    public Semester Semester { get; set; }
    public string? InstructorName { get; set; }
}

public class ScheduleConflict
{
    public string CourseCode { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}

public class DashboardCounts
{
    public int TotalStudents { get; set; }
    public int ActiveStudents { get; set; }
    public int TotalDepartments { get; set; }
    public int TotalCourses { get; set; }
    public int TotalEnrollments { get; set; }
}

public class EnrollmentSummary
{
    public EnrollmentStatus Status { get; set; }
    public decimal? Grade { get; set; }
    public int CreditHours { get; set; }
}
