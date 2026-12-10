using System.Data;
using System.Globalization;

namespace StudentManagementSystem.Services.ReportServices;

public sealed class ReportService : IReportService
{
    private static readonly Dictionary<ReportType, string> Titles = new()
    {
        [ReportType.AllStudents] = "All Students Report",
        [ReportType.StudentsByDepartment] = "Students by Department",
        [ReportType.StudentsByAcademicYear] = "Students by Academic Year",
        [ReportType.StudentsByStatus] = "Students by Status",
        [ReportType.Departments] = "Departments Report",
        [ReportType.Courses] = "Courses Report",
        [ReportType.CoursesByDepartment] = "Courses by Department",
        [ReportType.StudentEnrollment] = "Student Enrollment Report",
        [ReportType.StudentsInEachCourse] = "Students Enrolled in Each Course"
    };

    private readonly IReportRepository _reports;
    private readonly IStudentRepository _students;
    private readonly ICurrentUserService _current;

    public ReportService(IReportRepository reports, IStudentRepository students, ICurrentUserService current)
    {
        _reports = reports;
        _students = students;
        _current = current;
    }

    public async Task<OperationResult<ReportTable>> GenerateAsync(ReportType type, ReportFilter filter, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = new OperationResult<ReportTable>();

        if (filter.DateFrom.HasValue && filter.DateTo.HasValue && filter.DateFrom.Value.Date > filter.DateTo.Value.Date)
        {
            result.AddField(nameof(ReportFilter.DateFrom), "The 'from' date must be earlier than or equal to the 'to' date.");
            return result;
        }

        StudentListDto? student = null;
        if (type == ReportType.StudentAcademic || type == ReportType.StudentTimetable)
        {
            var code = (filter.StudentCode ?? string.Empty).Trim();
            if (code.Length == 0)
            {
                result.AddField(nameof(ReportFilter.StudentCode), "Enter a Student ID for this report.");
                return result;
            }

            student = await _students.FindByCodeAsync(code, ct);
            if (student == null)
            {
                result.AddField(nameof(ReportFilter.StudentCode), "No student found with this Student ID.");
                return result;
            }
        }

        ReportTable table;
        if (type == ReportType.StudentAcademic)
        {
            table = await BuildAcademicReportAsync(student!, ct);
        }
        else
        {
            var data = await _reports.GetReportTableAsync(type, filter, student?.Id, ct);
            var title = type == ReportType.StudentTimetable
                ? $"Timetable - {student!.FullName} ({student.StudentId})"
                : Titles[type];
            table = FromDataTable(title, data);
        }

        table.Subtitle = $"Generated on {DateTime.Now:yyyy-MM-dd HH:mm}  |  Records: {table.Rows.Count}";
        result.Value = table;
        return result;
    }

    private static ReportTable FromDataTable(string title, DataTable data)
    {
        var table = new ReportTable
        {
            Title = title,
            Columns = data.Columns.Cast<DataColumn>().Select(c => c.ColumnName).ToList()
        };

        foreach (DataRow row in data.Rows)
        {
            table.Rows.Add(data.Columns.Cast<DataColumn>()
                .Select(c => Convert.ToString(row[c], CultureInfo.InvariantCulture) ?? string.Empty)
                .ToArray());
        }
        return table;
    }

    /// <summary>Uses a DataSet: Tables[0] = student header, Tables[1] = enrollments.</summary>
    private async Task<ReportTable> BuildAcademicReportAsync(StudentListDto student, CancellationToken ct)
    {
        var dataSet = await _students.GetAcademicDataSetAsync(student.Id, ct);
        var header = dataSet.Tables[0].Rows.Count > 0 ? dataSet.Tables[0].Rows[0] : null;
        var enrollments = dataSet.Tables[1];

        var table = new ReportTable
        {
            Title = $"Academic Report - {student.FullName} ({student.StudentId})",
            Columns = new List<string> { "Course Code", "Course", "Credits", "Year", "Semester", "Grade", "Status" }
        };

        var grades = new List<decimal>();
        var credits = 0;

        foreach (DataRow row in enrollments.Rows)
        {
            decimal? grade = row["Grade"] is decimal g ? g : null;
            if (grade.HasValue)
                grades.Add(grade.Value);
            credits += Convert.ToInt32(row["CreditHours"]);

            table.Rows.Add(new[]
            {
                Convert.ToString(row["CourseCode"]) ?? string.Empty,
                Convert.ToString(row["CourseName"]) ?? string.Empty,
                Convert.ToString(row["CreditHours"], CultureInfo.InvariantCulture) ?? string.Empty,
                Convert.ToString(row["AcademicYear"], CultureInfo.InvariantCulture) ?? string.Empty,
                Convert.ToString(row["Semester"]) ?? string.Empty,
                Formats.Grade(grade),
                Convert.ToString(row["Status"]) ?? string.Empty
            });
        }

        if (enrollments.Rows.Count > 0)
        {
            var department = header == null ? string.Empty : Convert.ToString(header["Department"]) ?? string.Empty;
            var year = header == null ? string.Empty : Convert.ToString(header["AcademicYear"], CultureInfo.InvariantCulture) ?? string.Empty;

            table.Rows.Add(new[]
            {
                "TOTAL", $"{department} - Year {year}", credits.ToString(CultureInfo.InvariantCulture), "", "",
                grades.Count > 0 ? grades.Average().ToString("0.##", CultureInfo.InvariantCulture) + " (avg)" : "-", ""
            });
        }

        return table;
    }
}
