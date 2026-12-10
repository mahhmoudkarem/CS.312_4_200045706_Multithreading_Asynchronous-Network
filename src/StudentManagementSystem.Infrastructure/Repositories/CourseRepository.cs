using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

public sealed class CourseRepository : ICourseRepository
{
    private const string ListSelect = @"
        SELECT c.Id, c.CourseCode, c.CourseName, d.Name AS Department, c.CreditHours, c.AcademicYear, c.Semester,
               c.InstructorName, (SELECT COUNT(*) FROM Enrollments e WHERE e.CourseId = c.Id) AS EnrolledCount
        FROM Courses c
        INNER JOIN Departments d ON d.Id = c.DepartmentId";

    private readonly SqlDb _db;

    public CourseRepository(SqlDb db)
    {
        _db = db;
    }

    private static CourseDto MapDto(SqlDataReader r) => new()
    {
        Id = r.Int("Id"),
        CourseCode = r.Str("CourseCode"),
        CourseName = r.Str("CourseName"),
        Department = r.Str("Department"),
        CreditHours = r.Int("CreditHours"),
        AcademicYear = r.Int("AcademicYear"),
        Semester = (Semester)r.Int("Semester"),
        InstructorName = r.StrN("InstructorName"),
        EnrolledCount = r.Int("EnrolledCount")
    };

    public Task<List<CourseDto>> SearchAsync(CourseFilter filter, CancellationToken ct = default)
    {
        const string filterSql = @"
            WHERE (@Text IS NULL OR c.CourseName LIKE '%' + @Text + '%' OR c.CourseCode LIKE '%' + @Text + '%')
              AND (@DepartmentId IS NULL OR c.DepartmentId = @DepartmentId)
              AND (@AcademicYear IS NULL OR c.AcademicYear = @AcademicYear)
              AND (@Semester IS NULL OR c.Semester = @Semester)
            ORDER BY d.Name, c.AcademicYear, c.Semester, c.CourseCode";

        return _db.QueryAsync(ListSelect + filterSql, new[]
        {
            Sql.NVar("@Text", Sql.LikeOrNull(filter.Text), 200),
            Sql.Int("@DepartmentId", filter.DepartmentId),
            Sql.Int("@AcademicYear", filter.AcademicYear),
            Sql.Int("@Semester", Sql.EnumInt(filter.Semester))
        }, MapDto, ct);
    }

    public Task<List<LookupItem>> GetLookupAsync(CancellationToken ct = default)
    {
        return _db.QueryAsync(
            "SELECT Id, CourseCode + N' - ' + CourseName AS Name, ISNULL(InstructorName, N'') AS Extra FROM Courses ORDER BY CourseCode",
            Sql.None,
            r => new LookupItem { Id = r.Int("Id"), Name = r.Str("Name"), Extra = r.Str("Extra") }, ct);
    }

    public Task<CourseRecord?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return _db.QuerySingleAsync(
            @"SELECT Id, CourseCode, CourseName, Description, CreditHours, DepartmentId, AcademicYear, Semester, InstructorName
              FROM Courses WHERE Id = @Id",
            new[] { Sql.Int("@Id", id) },
            r => new CourseRecord
            {
                Id = r.Int("Id"),
                CourseCode = r.Str("CourseCode"),
                CourseName = r.Str("CourseName"),
                Description = r.StrN("Description"),
                CreditHours = r.Int("CreditHours"),
                DepartmentId = r.Int("DepartmentId"),
                AcademicYear = r.Int("AcademicYear"),
                Semester = (Semester)r.Int("Semester"),
                InstructorName = r.StrN("InstructorName")
            }, ct);
    }

    public async Task<bool> CodeExistsAsync(string courseCode, int? excludeId, CancellationToken ct = default)
    {
        var count = await _db.ExecuteCountAsync(
            "SELECT COUNT(*) FROM Courses WHERE CourseCode = @Code AND (@ExcludeId IS NULL OR Id <> @ExcludeId)",
            new[] { Sql.NVar("@Code", courseCode, 20), Sql.Int("@ExcludeId", excludeId) }, ct);
        return count > 0;
    }

    private static SqlParameter[] InputParameters(CourseInput input) => new[]
    {
        Sql.NVar("@Code", input.CourseCode, 20),
        Sql.NVar("@Name", input.CourseName, 150),
        Sql.NVar("@Description", input.Description, 500),
        Sql.Int("@Credits", input.CreditHours),
        Sql.Int("@DepartmentId", input.DepartmentId),
        Sql.Int("@AcademicYear", input.AcademicYear),
        Sql.Int("@Semester", (int)input.Semester),
        Sql.NVar("@Instructor", input.InstructorName, 100)
    };

    public Task<int> InsertAsync(CourseInput input, CancellationToken ct = default)
    {
        return _db.ExecuteInsertAsync(
            @"INSERT INTO Courses (CourseCode, CourseName, Description, CreditHours, DepartmentId, AcademicYear, Semester, InstructorName, CreatedAt, UpdatedAt)
              VALUES (@Code, @Name, @Description, @Credits, @DepartmentId, @AcademicYear, @Semester, @Instructor, SYSDATETIME(), SYSDATETIME())",
            InputParameters(input), ct);
    }

    public async Task UpdateAsync(int id, CourseInput input, CancellationToken ct = default)
    {
        var parameters = InputParameters(input).Append(Sql.Int("@Id", id)).ToArray();
        await _db.ExecuteNonQueryAsync(
            @"UPDATE Courses
              SET CourseCode = @Code, CourseName = @Name, Description = @Description, CreditHours = @Credits,
                  DepartmentId = @DepartmentId, AcademicYear = @AcademicYear, Semester = @Semester,
                  InstructorName = @Instructor, UpdatedAt = SYSDATETIME()
              WHERE Id = @Id",
            parameters, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        // Schedules of the course are removed by the ON DELETE CASCADE foreign key.
        await _db.ExecuteNonQueryAsync("DELETE FROM Courses WHERE Id = @Id", new[] { Sql.Int("@Id", id) }, ct);
    }

    public Task<int> CountEnrollmentsAsync(int courseId, CancellationToken ct = default)
    {
        return _db.ExecuteCountAsync("SELECT COUNT(*) FROM Enrollments WHERE CourseId = @Id",
            new[] { Sql.Int("@Id", courseId) }, ct);
    }

    public Task<List<CourseDto>> GetAvailableForStudentAsync(int studentId, int departmentId, int academicYear, Semester semester, CancellationToken ct = default)
    {
        const string filterSql = @"
            WHERE c.DepartmentId = @DepartmentId AND c.AcademicYear = @AcademicYear AND c.Semester = @Semester
              AND NOT EXISTS (SELECT 1 FROM Enrollments e WHERE e.CourseId = c.Id AND e.StudentId = @StudentId)
            ORDER BY c.CourseCode";

        return _db.QueryAsync(ListSelect + filterSql, new[]
        {
            Sql.Int("@DepartmentId", departmentId),
            Sql.Int("@AcademicYear", academicYear),
            Sql.Int("@Semester", (int)semester),
            Sql.Int("@StudentId", studentId)
        }, MapDto, ct);
    }
}
