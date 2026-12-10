using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

public sealed class DashboardRepository : IDashboardRepository
{
    private readonly SqlDb _db;

    public DashboardRepository(SqlDb db)
    {
        _db = db;
    }

    public async Task<DashboardCounts> GetCountsAsync(CancellationToken ct = default)
    {
        const string sql = @"
            SELECT (SELECT COUNT(*) FROM Students)                    AS TotalStudents,
                   (SELECT COUNT(*) FROM Students WHERE Status = 1)   AS ActiveStudents,
                   (SELECT COUNT(*) FROM Departments)                 AS TotalDepartments,
                   (SELECT COUNT(*) FROM Courses)                     AS TotalCourses,
                   (SELECT COUNT(*) FROM Enrollments)                 AS TotalEnrollments";

        var counts = await _db.QuerySingleAsync(sql, Sql.None, r => new DashboardCounts
        {
            TotalStudents = r.Int("TotalStudents"),
            ActiveStudents = r.Int("ActiveStudents"),
            TotalDepartments = r.Int("TotalDepartments"),
            TotalCourses = r.Int("TotalCourses"),
            TotalEnrollments = r.Int("TotalEnrollments")
        }, ct);

        return counts ?? new DashboardCounts();
    }

    public Task<List<ChartItem>> GetStudentsByDepartmentAsync(CancellationToken ct = default)
    {
        const string sql = @"
            SELECT d.Name AS Label, COUNT(s.Id) AS Value
            FROM Departments d
            LEFT JOIN Students s ON s.DepartmentId = d.Id
            GROUP BY d.Name
            ORDER BY COUNT(s.Id) DESC, d.Name";

        return _db.QueryAsync(sql, Sql.None, r => new ChartItem { Label = r.Str("Label"), Value = r.Int("Value") }, ct);
    }

    public Task<List<ChartItem>> GetStudentsByYearAsync(CancellationToken ct = default)
    {
        const string sql = @"
            SELECT 'Year ' + CAST(y.YearNo AS NVARCHAR(2)) AS Label, COUNT(s.Id) AS Value
            FROM (VALUES (1), (2), (3), (4)) AS y(YearNo)
            LEFT JOIN Students s ON s.AcademicYear = y.YearNo
            GROUP BY y.YearNo
            ORDER BY y.YearNo";

        return _db.QueryAsync(sql, Sql.None, r => new ChartItem { Label = r.Str("Label"), Value = r.Int("Value") }, ct);
    }

    public Task<List<StudentListDto>> GetRecentRegistrationsAsync(int count, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT TOP (@Count) s.Id, s.StudentId, s.FullName, d.Name AS Department, s.AcademicYear, s.Status,
                   s.PhoneNumber AS Phone, s.Email, s.CreatedAt AS RegisteredOn
            FROM Students s
            INNER JOIN Departments d ON d.Id = s.DepartmentId
            ORDER BY s.CreatedAt DESC, s.Id DESC";

        return _db.QueryAsync(sql, new[] { Sql.Int("@Count", count) }, r => new StudentListDto
        {
            Id = r.Int("Id"),
            StudentId = r.Str("StudentId"),
            FullName = r.Str("FullName"),
            Department = r.Str("Department"),
            AcademicYear = r.Int("AcademicYear"),
            Status = (StudentStatus)r.Int("Status"),
            Phone = r.Str("Phone"),
            Email = r.Str("Email"),
            RegisteredOn = r.Date("RegisteredOn")
        }, ct);
    }

    public Task<List<EnrollmentSummary>> GetEnrollmentSummaryAsync(int studentId, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT e.Status, e.Grade, c.CreditHours
            FROM Enrollments e
            INNER JOIN Courses c ON c.Id = e.CourseId
            WHERE e.StudentId = @StudentId";

        return _db.QueryAsync(sql, new[] { Sql.Int("@StudentId", studentId) }, r => new EnrollmentSummary
        {
            Status = (EnrollmentStatus)r.Int("Status"),
            Grade = r.DecN("Grade"),
            CreditHours = r.Int("CreditHours")
        }, ct);
    }
}
