using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

public sealed class StudentRepository : IStudentRepository
{
    private const string ListSelect = @"
        SELECT s.Id, s.StudentId, s.FullName, d.Name AS Department, s.AcademicYear, s.Status,
               s.PhoneNumber AS Phone, s.Email, s.CreatedAt AS RegisteredOn
        FROM Students s
        INNER JOIN Departments d ON d.Id = s.DepartmentId";

    private const string SearchFilter = @"
        WHERE (@Text IS NULL OR s.FullName LIKE '%' + @Text + '%' OR s.StudentId LIKE '%' + @Text + '%')
          AND (@DepartmentId IS NULL OR s.DepartmentId = @DepartmentId)
          AND (@AcademicYear IS NULL OR s.AcademicYear = @AcademicYear)
          AND (@Status IS NULL OR s.Status = @Status)";

    private readonly SqlDb _db;

    public StudentRepository(SqlDb db)
    {
        _db = db;
    }

    private static SqlParameter[] FilterParameters(StudentSearchFilter f) => new[]
    {
        Sql.NVar("@Text", Sql.LikeOrNull(f.Text), 200),
        Sql.Int("@DepartmentId", f.DepartmentId),
        Sql.Int("@AcademicYear", f.AcademicYear),
        Sql.Int("@Status", Sql.EnumInt(f.Status))
    };

    private static StudentListDto MapList(SqlDataReader r) => new()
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
    };

    public Task<List<StudentListDto>> SearchAsync(StudentSearchFilter filter, CancellationToken ct = default)
    {
        return _db.QueryAsync(ListSelect + SearchFilter + " ORDER BY s.FullName", FilterParameters(filter), MapList, ct);
    }

    public Task<DataTable> SearchTableAsync(StudentSearchFilter filter, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT s.Id AS Id, s.StudentId AS [Student ID], s.FullName AS [Full Name], d.Name AS Department,
                   s.AcademicYear AS [Year],
                   CASE s.Status WHEN 1 THEN 'Active' WHEN 2 THEN 'Graduated' ELSE 'Suspended' END AS Status,
                   s.PhoneNumber AS Phone, s.Email AS Email, s.CreatedAt AS Registered
            FROM Students s
            INNER JOIN Departments d ON d.Id = s.DepartmentId";

        return _db.FillTableAsync(sql + SearchFilter + " ORDER BY s.FullName", FilterParameters(filter), ct);
    }

    public Task<List<StudentListDto>> GetByDepartmentAsync(int departmentId, CancellationToken ct = default)
    {
        return _db.QueryAsync(ListSelect + " WHERE s.DepartmentId = @DepartmentId ORDER BY s.FullName",
            new[] { Sql.Int("@DepartmentId", departmentId) }, MapList, ct);
    }

    public Task<StudentListDto?> FindByCodeAsync(string studentCode, CancellationToken ct = default)
    {
        return _db.QuerySingleAsync(ListSelect + " WHERE s.StudentId = @Code",
            new[] { Sql.NVar("@Code", studentCode, 20) }, MapList, ct);
    }

    public Task<StudentRecord?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT s.Id, s.StudentId, s.FullName, s.NationalId, s.DateOfBirth, s.Gender, s.PhoneNumber, s.Email, s.Address,
                   s.FacultyId, f.Name AS FacultyName, s.DepartmentId, d.Name AS DepartmentName, s.AcademicYear,
                   s.EnrollmentDate, s.Status, s.UserId, s.CreatedAt, s.UpdatedAt
            FROM Students s
            INNER JOIN Faculties f ON f.Id = s.FacultyId
            INNER JOIN Departments d ON d.Id = s.DepartmentId
            WHERE s.Id = @Id";

        return _db.QuerySingleAsync(sql, new[] { Sql.Int("@Id", id) }, r => new StudentRecord
        {
            Id = r.Int("Id"),
            StudentId = r.Str("StudentId"),
            FullName = r.Str("FullName"),
            NationalId = r.Str("NationalId"),
            DateOfBirth = r.Date("DateOfBirth"),
            Gender = (Gender)r.Int("Gender"),
            PhoneNumber = r.Str("PhoneNumber"),
            Email = r.Str("Email"),
            Address = r.Str("Address"),
            FacultyId = r.Int("FacultyId"),
            FacultyName = r.Str("FacultyName"),
            DepartmentId = r.Int("DepartmentId"),
            DepartmentName = r.Str("DepartmentName"),
            AcademicYear = r.Int("AcademicYear"),
            EnrollmentDate = r.Date("EnrollmentDate"),
            Status = (StudentStatus)r.Int("Status"),
            UserId = r.Int("UserId"),
            CreatedAt = r.Date("CreatedAt"),
            UpdatedAt = r.Date("UpdatedAt")
        }, ct);
    }

    public Task<int> CountEnrollmentsAsync(int studentId, CancellationToken ct = default)
    {
        return _db.ExecuteCountAsync("SELECT COUNT(*) FROM Enrollments WHERE StudentId = @Id",
            new[] { Sql.Int("@Id", studentId) }, ct);
    }

    public Task<int> CountActiveEnrollmentsAsync(int studentId, CancellationToken ct = default)
    {
        return _db.ExecuteCountAsync("SELECT COUNT(*) FROM Enrollments WHERE StudentId = @Id AND Status = 1",
            new[] { Sql.Int("@Id", studentId) }, ct);
    }

    public async Task<bool> NationalIdExistsAsync(string nationalId, int? excludeId, CancellationToken ct = default)
    {
        var count = await _db.ExecuteCountAsync(
            "SELECT COUNT(*) FROM Students WHERE NationalId = @NationalId AND (@ExcludeId IS NULL OR Id <> @ExcludeId)",
            new[] { Sql.NVar("@NationalId", nationalId, 14), Sql.Int("@ExcludeId", excludeId) }, ct);
        return count > 0;
    }

    public async Task<string?> GetLastStudentCodeAsync(string prefix, CancellationToken ct = default)
    {
        var value = await _db.ExecuteScalarAsync(
            "SELECT MAX(StudentId) FROM Students WHERE StudentId LIKE @Prefix + '%'",
            new[] { Sql.NVar("@Prefix", prefix, 10) }, ct);
        return value as string;
    }

    public Task<int> InsertAsync(StudentRecord s, CancellationToken ct = default)
    {
        const string sql = @"
            INSERT INTO Students (StudentId, FullName, NationalId, DateOfBirth, Gender, PhoneNumber, Email, Address,
                                  FacultyId, DepartmentId, AcademicYear, EnrollmentDate, Status, UserId, CreatedAt, UpdatedAt)
            VALUES (@StudentId, @FullName, @NationalId, @DateOfBirth, @Gender, @Phone, @Email, @Address,
                    @FacultyId, @DepartmentId, @AcademicYear, @EnrollmentDate, @Status, @UserId, @CreatedAt, @UpdatedAt)";

        return _db.ExecuteInsertAsync(sql, new[]
        {
            Sql.NVar("@StudentId", s.StudentId, 20),
            Sql.NVar("@FullName", s.FullName, 150),
            Sql.NVar("@NationalId", s.NationalId, 14),
            Sql.Date("@DateOfBirth", s.DateOfBirth),
            Sql.Int("@Gender", (int)s.Gender),
            Sql.NVar("@Phone", s.PhoneNumber, 20),
            Sql.NVar("@Email", s.Email, 150),
            Sql.NVar("@Address", s.Address, 250),
            Sql.Int("@FacultyId", s.FacultyId),
            Sql.Int("@DepartmentId", s.DepartmentId),
            Sql.Int("@AcademicYear", s.AcademicYear),
            Sql.DateTime2("@EnrollmentDate", s.EnrollmentDate),
            Sql.Int("@Status", (int)s.Status),
            Sql.Int("@UserId", s.UserId),
            Sql.DateTime2("@CreatedAt", s.CreatedAt),
            Sql.DateTime2("@UpdatedAt", s.UpdatedAt)
        }, ct);
    }

    public async Task UpdateAsync(StudentRecord s, CancellationToken ct = default)
    {
        const string sql = @"
            UPDATE Students
            SET FullName = @FullName, NationalId = @NationalId, DateOfBirth = @DateOfBirth, Gender = @Gender,
                PhoneNumber = @Phone, Email = @Email, Address = @Address, FacultyId = @FacultyId,
                DepartmentId = @DepartmentId, AcademicYear = @AcademicYear, Status = @Status, UpdatedAt = SYSDATETIME()
            WHERE Id = @Id";

        await _db.ExecuteNonQueryAsync(sql, new[]
        {
            Sql.NVar("@FullName", s.FullName, 150),
            Sql.NVar("@NationalId", s.NationalId, 14),
            Sql.Date("@DateOfBirth", s.DateOfBirth),
            Sql.Int("@Gender", (int)s.Gender),
            Sql.NVar("@Phone", s.PhoneNumber, 20),
            Sql.NVar("@Email", s.Email, 150),
            Sql.NVar("@Address", s.Address, 250),
            Sql.Int("@FacultyId", s.FacultyId),
            Sql.Int("@DepartmentId", s.DepartmentId),
            Sql.Int("@AcademicYear", s.AcademicYear),
            Sql.Int("@Status", (int)s.Status),
            Sql.Int("@Id", s.Id)
        }, ct);
    }

    public async Task UpdateStatusAsync(int id, StudentStatus status, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync(
            "UPDATE Students SET Status = @Status, UpdatedAt = SYSDATETIME() WHERE Id = @Id",
            new[] { Sql.Int("@Status", (int)status), Sql.Int("@Id", id) }, ct);
    }

    public async Task UpdateContactAsync(int id, ContactUpdateInput contact, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync(
            "UPDATE Students SET PhoneNumber = @Phone, Email = @Email, Address = @Address, UpdatedAt = SYSDATETIME() WHERE Id = @Id",
            new[]
            {
                Sql.NVar("@Phone", contact.PhoneNumber, 20),
                Sql.NVar("@Email", contact.Email, 150),
                Sql.NVar("@Address", contact.Address, 250),
                Sql.Int("@Id", id)
            }, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync("DELETE FROM Students WHERE Id = @Id", new[] { Sql.Int("@Id", id) }, ct);
    }

    public Task<DataSet> GetAcademicDataSetAsync(int studentId, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT s.StudentId, s.FullName, d.Name AS Department, s.AcademicYear
            FROM Students s INNER JOIN Departments d ON d.Id = s.DepartmentId
            WHERE s.Id = @Id;

            SELECT c.CourseCode, c.CourseName, c.CreditHours, c.AcademicYear,
                   CASE c.Semester WHEN 1 THEN 'First' ELSE 'Second' END AS Semester,
                   e.Grade,
                   CASE e.Status WHEN 1 THEN 'Enrolled' WHEN 2 THEN 'Completed' ELSE 'Failed' END AS Status
            FROM Enrollments e INNER JOIN Courses c ON c.Id = e.CourseId
            WHERE e.StudentId = @Id
            ORDER BY c.AcademicYear, c.Semester, c.CourseCode;";

        return _db.FillDataSetAsync(sql, new[] { Sql.Int("@Id", studentId) }, ct);
    }
}
