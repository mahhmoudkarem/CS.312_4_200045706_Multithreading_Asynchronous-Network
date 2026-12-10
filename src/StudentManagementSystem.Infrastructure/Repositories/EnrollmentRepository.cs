using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

public sealed class EnrollmentRepository : IEnrollmentRepository
{
    private const string ListSelect = @"
        SELECT e.Id, s.StudentId AS StudentCode, s.FullName AS StudentName, c.CourseCode, c.CourseName,
               d.Name AS Department, c.AcademicYear, c.Semester, c.CreditHours,
               e.EnrollmentDate AS EnrolledOn, e.Grade, e.Status
        FROM Enrollments e
        INNER JOIN Students s ON s.Id = e.StudentId
        INNER JOIN Courses c ON c.Id = e.CourseId
        INNER JOIN Departments d ON d.Id = c.DepartmentId";

    private readonly SqlDb _db;

    public EnrollmentRepository(SqlDb db)
    {
        _db = db;
    }

    private static EnrollmentDto Map(SqlDataReader r) => new()
    {
        Id = r.Int("Id"),
        StudentCode = r.Str("StudentCode"),
        StudentName = r.Str("StudentName"),
        CourseCode = r.Str("CourseCode"),
        CourseName = r.Str("CourseName"),
        Department = r.Str("Department"),
        AcademicYear = r.Int("AcademicYear"),
        Semester = (Semester)r.Int("Semester"),
        CreditHours = r.Int("CreditHours"),
        EnrolledOn = r.Date("EnrolledOn"),
        Grade = r.DecN("Grade"),
        Status = (EnrollmentStatus)r.Int("Status")
    };

    public Task<List<EnrollmentDto>> SearchAsync(EnrollmentFilter filter, CancellationToken ct = default)
    {
        const string filterSql = @"
            WHERE (@Text IS NULL OR s.FullName LIKE '%' + @Text + '%' OR s.StudentId LIKE '%' + @Text + '%'
                   OR c.CourseName LIKE '%' + @Text + '%' OR c.CourseCode LIKE '%' + @Text + '%')
              AND (@DepartmentId IS NULL OR c.DepartmentId = @DepartmentId)
              AND (@AcademicYear IS NULL OR c.AcademicYear = @AcademicYear)
              AND (@Semester IS NULL OR c.Semester = @Semester)
              AND (@CourseId IS NULL OR e.CourseId = @CourseId)
            ORDER BY c.CourseCode, s.FullName";

        return _db.QueryAsync(ListSelect + filterSql, new[]
        {
            Sql.NVar("@Text", Sql.LikeOrNull(filter.Text), 200),
            Sql.Int("@DepartmentId", filter.DepartmentId),
            Sql.Int("@AcademicYear", filter.AcademicYear),
            Sql.Int("@Semester", Sql.EnumInt(filter.Semester)),
            Sql.Int("@CourseId", filter.CourseId)
        }, Map, ct);
    }

    public Task<List<EnrollmentDto>> GetByStudentAsync(int studentId, CancellationToken ct = default)
    {
        return _db.QueryAsync(
            ListSelect + " WHERE e.StudentId = @StudentId ORDER BY c.AcademicYear, c.Semester, c.CourseCode",
            new[] { Sql.Int("@StudentId", studentId) }, Map, ct);
    }

    public async Task<bool> ExistsAsync(int studentId, int courseId, CancellationToken ct = default)
    {
        var count = await _db.ExecuteCountAsync(
            "SELECT COUNT(*) FROM Enrollments WHERE StudentId = @StudentId AND CourseId = @CourseId",
            new[] { Sql.Int("@StudentId", studentId), Sql.Int("@CourseId", courseId) }, ct);
        return count > 0;
    }

    public Task<int> InsertAsync(int studentId, int courseId, CancellationToken ct = default)
    {
        return _db.ExecuteInsertAsync(
            "INSERT INTO Enrollments (StudentId, CourseId, EnrollmentDate, Status) VALUES (@StudentId, @CourseId, SYSDATETIME(), 1)",
            new[] { Sql.Int("@StudentId", studentId), Sql.Int("@CourseId", courseId) }, ct);
    }

    public async Task<bool> DeleteAsync(int enrollmentId, CancellationToken ct = default)
    {
        var rows = await _db.ExecuteNonQueryAsync("DELETE FROM Enrollments WHERE Id = @Id",
            new[] { Sql.Int("@Id", enrollmentId) }, ct);
        return rows > 0;
    }

    public async Task<bool> SetGradeAsync(int enrollmentId, decimal? grade, EnrollmentStatus status, CancellationToken ct = default)
    {
        var rows = await _db.ExecuteNonQueryAsync(
            "UPDATE Enrollments SET Grade = @Grade, Status = @Status WHERE Id = @Id",
            new[] { Sql.Dec("@Grade", grade), Sql.Int("@Status", (int)status), Sql.Int("@Id", enrollmentId) }, ct);
        return rows > 0;
    }
}
