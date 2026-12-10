using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

/// <summary>
/// One parameterized SQL statement per report. The only text that is concatenated into the SQL below is
/// constant column names defined in this class - every filter value travels as a typed SqlParameter.
/// </summary>
public sealed class ReportRepository : IReportRepository
{
    private readonly SqlDb _db;

    public ReportRepository(SqlDb db)
    {
        _db = db;
    }

    private static string DateRange(string column) =>
        $"(@From IS NULL OR {column} >= @From) AND (@To IS NULL OR {column} < DATEADD(DAY, 1, @To))";

    private static readonly string RangeStudentCreated = DateRange("s.CreatedAt");
    private static readonly string RangeDepartmentCreated = DateRange("d.CreatedAt");
    private static readonly string RangeCourseCreated = DateRange("c.CreatedAt");
    private static readonly string RangeEnrollmentDate = DateRange("e.EnrollmentDate");

    private const string StudentStatusText =
        "CASE s.Status WHEN 1 THEN 'Active' WHEN 2 THEN 'Graduated' ELSE 'Suspended' END";

    private const string SemesterText = "CASE c.Semester WHEN 1 THEN 'First' ELSE 'Second' END";

    private const string DayText =
        "CASE sc.DayOfWeek WHEN 0 THEN 'Sunday' WHEN 1 THEN 'Monday' WHEN 2 THEN 'Tuesday' WHEN 3 THEN 'Wednesday' " +
        "WHEN 4 THEN 'Thursday' WHEN 5 THEN 'Friday' ELSE 'Saturday' END";

    public Task<DataTable> GetReportTableAsync(ReportType type, ReportFilter f, int? studentId, CancellationToken ct = default)
    {
        var parameters = new[]
        {
            Sql.Int("@DeptId", f.DepartmentId),
            Sql.Int("@Year", f.AcademicYear),
            Sql.Int("@Semester", Sql.EnumInt(f.Semester)),
            Sql.DateTime2("@From", f.DateFrom?.Date),
            Sql.DateTime2("@To", f.DateTo?.Date),
            Sql.Int("@StudentId", studentId)
        };

        return _db.FillTableAsync(BuildSql(type), parameters, ct);
    }

    private static string BuildSql(ReportType type)
    {
        switch (type)
        {
            case ReportType.AllStudents:
                return $@"
                    SELECT s.StudentId AS [Student ID], s.FullName AS [Full Name], d.Name AS Department,
                           s.AcademicYear AS [Year], {StudentStatusText} AS Status, s.PhoneNumber AS Phone,
                           s.Email AS Email, CONVERT(NVARCHAR(10), s.CreatedAt, 23) AS Registered
                    FROM Students s
                    INNER JOIN Departments d ON d.Id = s.DepartmentId
                    WHERE (@DeptId IS NULL OR s.DepartmentId = @DeptId)
                      AND (@Year IS NULL OR s.AcademicYear = @Year)
                      AND {RangeStudentCreated}
                    ORDER BY s.FullName";

            case ReportType.StudentsByDepartment:
                return $@"
                    SELECT d.Name AS Department, COUNT(s.Id) AS Total,
                           ISNULL(SUM(CASE WHEN s.Status = 1 THEN 1 ELSE 0 END), 0) AS Active,
                           ISNULL(SUM(CASE WHEN s.Status = 2 THEN 1 ELSE 0 END), 0) AS Graduated,
                           ISNULL(SUM(CASE WHEN s.Status = 3 THEN 1 ELSE 0 END), 0) AS Suspended
                    FROM Departments d
                    LEFT JOIN Students s ON s.DepartmentId = d.Id
                         AND (@Year IS NULL OR s.AcademicYear = @Year)
                         AND {RangeStudentCreated}
                    WHERE (@DeptId IS NULL OR d.Id = @DeptId)
                    GROUP BY d.Name
                    ORDER BY d.Name";

            case ReportType.StudentsByAcademicYear:
                return $@"
                    SELECT 'Year ' + CAST(y.YearNo AS NVARCHAR(2)) AS [Academic Year], COUNT(s.Id) AS Total,
                           ISNULL(SUM(CASE WHEN s.Status = 1 THEN 1 ELSE 0 END), 0) AS Active,
                           ISNULL(SUM(CASE WHEN s.Status = 2 THEN 1 ELSE 0 END), 0) AS Graduated,
                           ISNULL(SUM(CASE WHEN s.Status = 3 THEN 1 ELSE 0 END), 0) AS Suspended
                    FROM (VALUES (1), (2), (3), (4)) AS y(YearNo)
                    LEFT JOIN Students s ON s.AcademicYear = y.YearNo
                         AND (@DeptId IS NULL OR s.DepartmentId = @DeptId)
                         AND {RangeStudentCreated}
                    WHERE (@Year IS NULL OR y.YearNo = @Year)
                    GROUP BY y.YearNo
                    ORDER BY y.YearNo";

            case ReportType.StudentsByStatus:
                return $@"
                    SELECT st.Name AS Status, COUNT(s.Id) AS Students,
                           ISNULL(CAST(ROUND(100.0 * COUNT(s.Id) / NULLIF(SUM(COUNT(s.Id)) OVER (), 0), 1) AS DECIMAL(5,1)), 0) AS [Percentage %]
                    FROM (VALUES (1, 'Active'), (2, 'Graduated'), (3, 'Suspended')) AS st(Id, Name)
                    LEFT JOIN Students s ON s.Status = st.Id
                         AND (@DeptId IS NULL OR s.DepartmentId = @DeptId)
                         AND (@Year IS NULL OR s.AcademicYear = @Year)
                         AND {RangeStudentCreated}
                    GROUP BY st.Id, st.Name
                    ORDER BY st.Id";

            case ReportType.Departments:
                return $@"
                    SELECT f.Name AS Faculty, d.Code AS Code, d.Name AS Department,
                           (SELECT COUNT(*) FROM Students s WHERE s.DepartmentId = d.Id) AS Students,
                           (SELECT COUNT(*) FROM Courses c WHERE c.DepartmentId = d.Id) AS Courses
                    FROM Departments d
                    INNER JOIN Faculties f ON f.Id = d.FacultyId
                    WHERE (@DeptId IS NULL OR d.Id = @DeptId)
                      AND {RangeDepartmentCreated}
                    ORDER BY d.Name";

            case ReportType.Courses:
                return $@"
                    SELECT c.CourseCode AS Code, c.CourseName AS Course, d.Name AS Department,
                           c.AcademicYear AS [Year], {SemesterText} AS Semester, c.CreditHours AS Credits,
                           ISNULL(c.InstructorName, '-') AS Instructor
                    FROM Courses c
                    INNER JOIN Departments d ON d.Id = c.DepartmentId
                    WHERE (@DeptId IS NULL OR c.DepartmentId = @DeptId)
                      AND (@Year IS NULL OR c.AcademicYear = @Year)
                      AND (@Semester IS NULL OR c.Semester = @Semester)
                      AND {RangeCourseCreated}
                    ORDER BY d.Name, c.AcademicYear, c.Semester, c.CourseCode";

            case ReportType.CoursesByDepartment:
                return $@"
                    SELECT d.Name AS Department, COUNT(c.Id) AS Courses,
                           ISNULL(SUM(c.CreditHours), 0) AS [Total Credit Hours]
                    FROM Departments d
                    LEFT JOIN Courses c ON c.DepartmentId = d.Id
                         AND (@Year IS NULL OR c.AcademicYear = @Year)
                         AND (@Semester IS NULL OR c.Semester = @Semester)
                         AND {RangeCourseCreated}
                    WHERE (@DeptId IS NULL OR d.Id = @DeptId)
                    GROUP BY d.Name
                    ORDER BY d.Name";

            case ReportType.StudentEnrollment:
                return $@"
                    SELECT s.StudentId AS [Student ID], s.FullName AS Student, d.Name AS Department,
                           c.CourseCode AS [Course Code], c.CourseName AS Course, {SemesterText} AS Semester,
                           CONVERT(NVARCHAR(10), e.EnrollmentDate, 23) AS [Enrolled On],
                           ISNULL(CAST(e.Grade AS NVARCHAR(10)), '-') AS Grade,
                           CASE e.Status WHEN 1 THEN 'Enrolled' WHEN 2 THEN 'Completed' ELSE 'Failed' END AS Status
                    FROM Enrollments e
                    INNER JOIN Students s ON s.Id = e.StudentId
                    INNER JOIN Courses c ON c.Id = e.CourseId
                    INNER JOIN Departments d ON d.Id = s.DepartmentId
                    WHERE (@DeptId IS NULL OR s.DepartmentId = @DeptId)
                      AND (@Year IS NULL OR c.AcademicYear = @Year)
                      AND (@Semester IS NULL OR c.Semester = @Semester)
                      AND {RangeEnrollmentDate}
                    ORDER BY s.FullName, c.CourseCode";

            case ReportType.StudentsInEachCourse:
                return $@"
                    SELECT c.CourseCode AS [Course Code], c.CourseName AS Course, s.StudentId AS [Student ID],
                           s.FullName AS Student, CONVERT(NVARCHAR(10), e.EnrollmentDate, 23) AS [Enrolled On],
                           ISNULL(CAST(e.Grade AS NVARCHAR(10)), '-') AS Grade
                    FROM Enrollments e
                    INNER JOIN Students s ON s.Id = e.StudentId
                    INNER JOIN Courses c ON c.Id = e.CourseId
                    WHERE (@DeptId IS NULL OR c.DepartmentId = @DeptId)
                      AND (@Year IS NULL OR c.AcademicYear = @Year)
                      AND (@Semester IS NULL OR c.Semester = @Semester)
                      AND {RangeEnrollmentDate}
                    ORDER BY c.CourseCode, s.FullName";

            case ReportType.StudentTimetable:
                return $@"
                    SELECT {DayText} AS Day,
                           CONVERT(NVARCHAR(5), sc.StartTime, 108) + ' - ' + CONVERT(NVARCHAR(5), sc.EndTime, 108) AS Time,
                           c.CourseCode AS [Course Code], c.CourseName AS Course, sc.Room AS Room,
                           sc.InstructorName AS Instructor
                    FROM Schedules sc
                    INNER JOIN Courses c ON c.Id = sc.CourseId
                    WHERE EXISTS (SELECT 1 FROM Enrollments e
                                  WHERE e.CourseId = c.Id AND e.StudentId = @StudentId AND e.Status = 1)
                    ORDER BY CASE sc.DayOfWeek WHEN 6 THEN 0 ELSE sc.DayOfWeek + 1 END, sc.StartTime";

            default:
                throw new ArgumentOutOfRangeException(nameof(type), type, "This report is not produced by a single SQL query.");
        }
    }
}
