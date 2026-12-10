using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

public sealed class ScheduleRepository : IScheduleRepository
{
    private const string ListSelect = @"
        SELECT sc.Id, sc.DayOfWeek AS DayNo, sc.StartTime, sc.EndTime, c.CourseCode, c.CourseName, sc.Room,
               sc.InstructorName AS Instructor, d.Name AS Department, c.AcademicYear, c.Semester
        FROM Schedules sc
        INNER JOIN Courses c ON c.Id = sc.CourseId
        INNER JOIN Departments d ON d.Id = c.DepartmentId";

    private readonly SqlDb _db;

    public ScheduleRepository(SqlDb db)
    {
        _db = db;
    }

    private static ScheduleDto Map(SqlDataReader r) => new()
    {
        Id = r.Int("Id"),
        Day = (DayOfWeek)r.Int("DayNo"),
        StartTime = r.Time("StartTime"),
        EndTime = r.Time("EndTime"),
        CourseCode = r.Str("CourseCode"),
        CourseName = r.Str("CourseName"),
        Room = r.Str("Room"),
        Instructor = r.Str("Instructor"),
        Department = r.Str("Department"),
        AcademicYear = r.Int("AcademicYear"),
        Semester = (Semester)r.Int("Semester")
    };

    public Task<List<ScheduleDto>> SearchAsync(ScheduleFilter filter, CancellationToken ct = default)
    {
        const string filterSql = @"
            WHERE (@Text IS NULL OR c.CourseName LIKE '%' + @Text + '%' OR c.CourseCode LIKE '%' + @Text + '%'
                   OR sc.Room LIKE '%' + @Text + '%' OR sc.InstructorName LIKE '%' + @Text + '%')
              AND (@DepartmentId IS NULL OR c.DepartmentId = @DepartmentId)
              AND (@AcademicYear IS NULL OR c.AcademicYear = @AcademicYear)
              AND (@Semester IS NULL OR c.Semester = @Semester)
              AND (@Day IS NULL OR sc.DayOfWeek = @Day)";

        return _db.QueryAsync(ListSelect + filterSql, new[]
        {
            Sql.NVar("@Text", Sql.LikeOrNull(filter.Text), 200),
            Sql.Int("@DepartmentId", filter.DepartmentId),
            Sql.Int("@AcademicYear", filter.AcademicYear),
            Sql.Int("@Semester", Sql.EnumInt(filter.Semester)),
            Sql.Int("@Day", Sql.EnumInt(filter.Day))
        }, Map, ct);
    }

    public Task<List<ScheduleDto>> GetStudentTimetableAsync(int studentId, CancellationToken ct = default)
    {
        const string filterSql = @"
            WHERE EXISTS (SELECT 1 FROM Enrollments e
                          WHERE e.CourseId = c.Id AND e.StudentId = @StudentId AND e.Status = 1)";

        return _db.QueryAsync(ListSelect + filterSql, new[] { Sql.Int("@StudentId", studentId) }, Map, ct);
    }

    public Task<ScheduleInput?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return _db.QuerySingleAsync(
            "SELECT CourseId, DayOfWeek AS DayNo, StartTime, EndTime, Room, InstructorName FROM Schedules WHERE Id = @Id",
            new[] { Sql.Int("@Id", id) },
            r => new ScheduleInput
            {
                CourseId = r.Int("CourseId"),
                Day = (DayOfWeek)r.Int("DayNo"),
                StartTime = r.Time("StartTime"),
                EndTime = r.Time("EndTime"),
                Room = r.Str("Room"),
                InstructorName = r.Str("InstructorName")
            }, ct);
    }

    private Task<ScheduleConflict?> FindConflictAsync(string column, string value, int size, ScheduleInput input, int excludeId, CancellationToken ct)
    {
        // "column" is one of two constant column names chosen by this class; the value is always a parameter.
        var sql = @"
            SELECT TOP (1) c.CourseCode, sc.StartTime, sc.EndTime
            FROM Schedules sc
            INNER JOIN Courses c ON c.Id = sc.CourseId
            WHERE sc.Id <> @ExcludeId AND sc.DayOfWeek = @Day AND sc." + column + @" = @Value
              AND sc.StartTime < @EndTime AND @StartTime < sc.EndTime";

        return _db.QuerySingleAsync(sql, new[]
        {
            Sql.Int("@ExcludeId", excludeId),
            Sql.Int("@Day", (int)input.Day),
            Sql.NVar("@Value", value, size),
            Sql.Time("@StartTime", input.StartTime),
            Sql.Time("@EndTime", input.EndTime)
        }, r => new ScheduleConflict
        {
            CourseCode = r.Str("CourseCode"),
            StartTime = r.Time("StartTime"),
            EndTime = r.Time("EndTime")
        }, ct);
    }

    public Task<ScheduleConflict?> FindRoomConflictAsync(ScheduleInput input, int excludeId, CancellationToken ct = default) =>
        FindConflictAsync("Room", input.Room, 30, input, excludeId, ct);

    public Task<ScheduleConflict?> FindInstructorConflictAsync(ScheduleInput input, int excludeId, CancellationToken ct = default) =>
        FindConflictAsync("InstructorName", input.InstructorName, 100, input, excludeId, ct);

    private static SqlParameter[] InputParameters(ScheduleInput input) => new[]
    {
        Sql.Int("@CourseId", input.CourseId),
        Sql.Int("@Day", (int)input.Day),
        Sql.Time("@StartTime", input.StartTime),
        Sql.Time("@EndTime", input.EndTime),
        Sql.NVar("@Room", input.Room, 30),
        Sql.NVar("@Instructor", input.InstructorName, 100)
    };

    public Task<int> InsertAsync(ScheduleInput input, CancellationToken ct = default)
    {
        return _db.ExecuteInsertAsync(
            @"INSERT INTO Schedules (CourseId, DayOfWeek, StartTime, EndTime, Room, InstructorName)
              VALUES (@CourseId, @Day, @StartTime, @EndTime, @Room, @Instructor)",
            InputParameters(input), ct);
    }

    public async Task<bool> UpdateAsync(int id, ScheduleInput input, CancellationToken ct = default)
    {
        var parameters = InputParameters(input).Append(Sql.Int("@Id", id)).ToArray();
        var rows = await _db.ExecuteNonQueryAsync(
            @"UPDATE Schedules
              SET CourseId = @CourseId, DayOfWeek = @Day, StartTime = @StartTime, EndTime = @EndTime,
                  Room = @Room, InstructorName = @Instructor
              WHERE Id = @Id", parameters, ct);
        return rows > 0;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var rows = await _db.ExecuteNonQueryAsync("DELETE FROM Schedules WHERE Id = @Id", new[] { Sql.Int("@Id", id) }, ct);
        return rows > 0;
    }
}
