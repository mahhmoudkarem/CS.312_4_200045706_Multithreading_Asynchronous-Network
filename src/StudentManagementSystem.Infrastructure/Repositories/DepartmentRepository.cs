using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

public sealed class DepartmentRepository : IDepartmentRepository
{
    private readonly SqlDb _db;

    public DepartmentRepository(SqlDb db)
    {
        _db = db;
    }

    public Task<List<LookupItem>> GetFacultiesAsync(CancellationToken ct = default)
    {
        return _db.QueryAsync("SELECT Id, Name FROM Faculties ORDER BY Name", Sql.None,
            r => new LookupItem { Id = r.Int("Id"), Name = r.Str("Name") }, ct);
    }

    public Task<List<LookupItem>> GetDepartmentLookupAsync(int? facultyId, CancellationToken ct = default)
    {
        return _db.QueryAsync(
            "SELECT Id, Name FROM Departments WHERE (@FacultyId IS NULL OR FacultyId = @FacultyId) ORDER BY Name",
            new[] { Sql.Int("@FacultyId", facultyId) },
            r => new LookupItem { Id = r.Int("Id"), Name = r.Str("Name") }, ct);
    }

    public Task<List<DepartmentDto>> SearchAsync(string? text, int? facultyId, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT d.Id, d.Code, d.Name, f.Name AS Faculty, d.Description,
                   (SELECT COUNT(*) FROM Students s WHERE s.DepartmentId = d.Id) AS StudentCount,
                   (SELECT COUNT(*) FROM Courses c WHERE c.DepartmentId = d.Id) AS CourseCount
            FROM Departments d
            INNER JOIN Faculties f ON f.Id = d.FacultyId
            WHERE (@Text IS NULL OR d.Name LIKE '%' + @Text + '%' OR d.Code LIKE '%' + @Text + '%')
              AND (@FacultyId IS NULL OR d.FacultyId = @FacultyId)
            ORDER BY f.Name, d.Name";

        return _db.QueryAsync(sql,
            new[] { Sql.NVar("@Text", Sql.LikeOrNull(text), 200), Sql.Int("@FacultyId", facultyId) },
            r => new DepartmentDto
            {
                Id = r.Int("Id"),
                Code = r.Str("Code"),
                Name = r.Str("Name"),
                Faculty = r.Str("Faculty"),
                Description = r.StrN("Description"),
                StudentCount = r.Int("StudentCount"),
                CourseCount = r.Int("CourseCount")
            }, ct);
    }

    public Task<DepartmentInput?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        return _db.QuerySingleAsync(
            "SELECT Name, Code, FacultyId, Description FROM Departments WHERE Id = @Id",
            new[] { Sql.Int("@Id", id) },
            r => new DepartmentInput
            {
                Name = r.Str("Name"),
                Code = r.Str("Code"),
                FacultyId = r.Int("FacultyId"),
                Description = r.StrN("Description")
            }, ct);
    }

    public async Task<bool> FacultyExistsAsync(int facultyId, CancellationToken ct = default)
    {
        var count = await _db.ExecuteCountAsync("SELECT COUNT(*) FROM Faculties WHERE Id = @Id",
            new[] { Sql.Int("@Id", facultyId) }, ct);
        return count > 0;
    }

    public async Task<bool> NameExistsAsync(int facultyId, string name, int? excludeId, CancellationToken ct = default)
    {
        var count = await _db.ExecuteCountAsync(
            "SELECT COUNT(*) FROM Departments WHERE FacultyId = @FacultyId AND Name = @Name AND (@ExcludeId IS NULL OR Id <> @ExcludeId)",
            new[] { Sql.Int("@FacultyId", facultyId), Sql.NVar("@Name", name, 100), Sql.Int("@ExcludeId", excludeId) }, ct);
        return count > 0;
    }

    public async Task<bool> CodeExistsAsync(int facultyId, string code, int? excludeId, CancellationToken ct = default)
    {
        var count = await _db.ExecuteCountAsync(
            "SELECT COUNT(*) FROM Departments WHERE FacultyId = @FacultyId AND Code = @Code AND (@ExcludeId IS NULL OR Id <> @ExcludeId)",
            new[] { Sql.Int("@FacultyId", facultyId), Sql.NVar("@Code", code, 10), Sql.Int("@ExcludeId", excludeId) }, ct);
        return count > 0;
    }

    public Task<int> InsertAsync(DepartmentInput input, CancellationToken ct = default)
    {
        return _db.ExecuteInsertAsync(
            "INSERT INTO Departments (Name, Code, FacultyId, Description, CreatedAt) VALUES (@Name, @Code, @FacultyId, @Description, SYSDATETIME())",
            new[]
            {
                Sql.NVar("@Name", input.Name, 100),
                Sql.NVar("@Code", input.Code, 10),
                Sql.Int("@FacultyId", input.FacultyId),
                Sql.NVar("@Description", input.Description, 500)
            }, ct);
    }

    public async Task UpdateAsync(int id, DepartmentInput input, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync(
            "UPDATE Departments SET Name = @Name, Code = @Code, FacultyId = @FacultyId, Description = @Description WHERE Id = @Id",
            new[]
            {
                Sql.NVar("@Name", input.Name, 100),
                Sql.NVar("@Code", input.Code, 10),
                Sql.Int("@FacultyId", input.FacultyId),
                Sql.NVar("@Description", input.Description, 500),
                Sql.Int("@Id", id)
            }, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync("DELETE FROM Departments WHERE Id = @Id", new[] { Sql.Int("@Id", id) }, ct);
    }

    public Task<int> CountStudentsAsync(int departmentId, CancellationToken ct = default)
    {
        return _db.ExecuteCountAsync("SELECT COUNT(*) FROM Students WHERE DepartmentId = @Id",
            new[] { Sql.Int("@Id", departmentId) }, ct);
    }

    public Task<int> CountCoursesAsync(int departmentId, CancellationToken ct = default)
    {
        return _db.ExecuteCountAsync("SELECT COUNT(*) FROM Courses WHERE DepartmentId = @Id",
            new[] { Sql.Int("@Id", departmentId) }, ct);
    }
}
