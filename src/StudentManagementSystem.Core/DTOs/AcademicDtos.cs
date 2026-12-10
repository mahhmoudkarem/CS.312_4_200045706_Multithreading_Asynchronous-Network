using System.ComponentModel;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.DTOs;

// ---------- Departments ----------
public class DepartmentInput
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int FacultyId { get; set; }
    public string? Description { get; set; }
}

public class DepartmentDto
{
    [Browsable(false)]
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Faculty { get; set; } = string.Empty;
    public string? Description { get; set; }

    [DisplayName("Students")]
    public int StudentCount { get; set; }

    [DisplayName("Courses")]
    public int CourseCount { get; set; }
}

// ---------- Courses ----------
public class CourseInput
{
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CreditHours { get; set; } = 3;
    public int DepartmentId { get; set; }
    public int AcademicYear { get; set; } = 1;
    public Semester Semester { get; set; } = Semester.First;
    public string? InstructorName { get; set; }
}

public class CourseFilter
{
    public string? Text { get; set; }
    public int? DepartmentId { get; set; }
    public int? AcademicYear { get; set; }
    public Semester? Semester { get; set; }
}

public class CourseDto
{
    [Browsable(false)]
    public int Id { get; set; }

    [DisplayName("Code")]
    public string CourseCode { get; set; } = string.Empty;

    [DisplayName("Course Name")]
    public string CourseName { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    [DisplayName("Credits")]
    public int CreditHours { get; set; }

    [DisplayName("Year")]
    public int AcademicYear { get; set; }

    public Semester Semester { get; set; }

    [DisplayName("Instructor")]
    public string? InstructorName { get; set; }

    [DisplayName("Enrolled")]
    public int EnrolledCount { get; set; }
}

// ---------- Enrollments ----------
public class EnrollmentFilter
{
    public string? Text { get; set; }
    public int? DepartmentId { get; set; }
    public int? AcademicYear { get; set; }
    public Semester? Semester { get; set; }
    public int? CourseId { get; set; }
}

public class EnrollmentDto
{
    [Browsable(false)]
    public int Id { get; set; }

    [DisplayName("Student ID")]
    public string StudentCode { get; set; } = string.Empty;

    [DisplayName("Student")]
    public string StudentName { get; set; } = string.Empty;

    [DisplayName("Code")]
    public string CourseCode { get; set; } = string.Empty;

    [DisplayName("Course")]
    public string CourseName { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    [DisplayName("Year")]
    public int AcademicYear { get; set; }

    public Semester Semester { get; set; }

    [DisplayName("Credits")]
    public int CreditHours { get; set; }

    [DisplayName("Enrolled On")]
    public DateTime EnrolledOn { get; set; }

    public decimal? Grade { get; set; }

    public EnrollmentStatus Status { get; set; }
}

// ---------- Schedules ----------
public class ScheduleInput
{
    public int CourseId { get; set; }
    public DayOfWeek Day { get; set; } = DayOfWeek.Saturday;
    public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);
    public TimeSpan EndTime { get; set; } = new TimeSpan(10, 30, 0);
    public string Room { get; set; } = string.Empty;
    public string InstructorName { get; set; } = string.Empty;
}

public class ScheduleFilter
{
    public string? Text { get; set; }
    public int? DepartmentId { get; set; }
    public int? AcademicYear { get; set; }
    public Semester? Semester { get; set; }
    public DayOfWeek? Day { get; set; }
}

public class ScheduleDto
{
    [Browsable(false)]
    public int Id { get; set; }

    public DayOfWeek Day { get; set; }

    [Browsable(false)]
    public TimeSpan StartTime { get; set; }

    [Browsable(false)]
    public TimeSpan EndTime { get; set; }

    public string Time => StudentManagementSystem.Core.Constants.Formats.Time(StartTime) + " - " + StudentManagementSystem.Core.Constants.Formats.Time(EndTime);

    [DisplayName("Code")]
    public string CourseCode { get; set; } = string.Empty;

    [DisplayName("Course")]
    public string CourseName { get; set; } = string.Empty;

    public string Room { get; set; } = string.Empty;

    public string Instructor { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    [DisplayName("Year")]
    public int AcademicYear { get; set; }

    public Semester Semester { get; set; }
}
