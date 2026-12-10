using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.DTOs;

public class ReportFilter
{
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public int? DepartmentId { get; set; }
    public int? AcademicYear { get; set; }
    public Semester? Semester { get; set; }

    /// <summary>Required for the student academic and student timetable reports.</summary>
    public string? StudentCode { get; set; }
}

public class ReportTable
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public List<string[]> Rows { get; set; } = new();
}
