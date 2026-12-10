using StudentManagementSystem.Infrastructure.Data;

namespace StudentManagementSystem.Infrastructure.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly SqlDb _db;

    public UserRepository(SqlDb db)
    {
        _db = db;
    }

    public Task<UserAuthRecord?> FindForLoginAsync(string username, string role, CancellationToken ct = default)
    {
        const string sql = @"
            SELECT u.Id AS UserId, u.Username, u.PasswordHash, u.IsActive, r.Name AS RoleName,
                   s.Id AS StudentDbId, s.FullName AS StudentName
            FROM Users u
            INNER JOIN Roles r ON r.Id = u.RoleId
            LEFT JOIN Students s ON s.UserId = u.Id
            WHERE u.Username = @Username AND r.Name = @Role";

        return _db.QuerySingleAsync(sql,
            new[] { Sql.NVar("@Username", username, 50), Sql.NVar("@Role", role, 50) },
            r => new UserAuthRecord
            {
                UserId = r.Int("UserId"),
                Username = r.Str("Username"),
                PasswordHash = r.Str("PasswordHash"),
                IsActive = r.Bool("IsActive"),
                RoleName = r.Str("RoleName"),
                StudentDbId = r.IntN("StudentDbId"),
                StudentName = r.StrN("StudentName")
            }, ct);
    }

    public async Task UpdateLastLoginAsync(int userId, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync(
            "UPDATE Users SET LastLoginAt = SYSDATETIME() WHERE Id = @Id",
            new[] { Sql.Int("@Id", userId) }, ct);
    }

    public async Task<string?> GetPasswordHashAsync(int userId, CancellationToken ct = default)
    {
        var value = await _db.ExecuteScalarAsync(
            "SELECT PasswordHash FROM Users WHERE Id = @Id",
            new[] { Sql.Int("@Id", userId) }, ct);
        return value as string;
    }

    public async Task UpdatePasswordHashAsync(int userId, string passwordHash, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync(
            "UPDATE Users SET PasswordHash = @Hash WHERE Id = @Id",
            new[] { Sql.NVar("@Hash", passwordHash, 100), Sql.Int("@Id", userId) }, ct);
    }

    public async Task<int?> GetRoleIdAsync(string roleName, CancellationToken ct = default)
    {
        var value = await _db.ExecuteScalarAsync(
            "SELECT Id FROM Roles WHERE Name = @Name",
            new[] { Sql.NVar("@Name", roleName, 50) }, ct);
        return value == null ? null : Convert.ToInt32(value);
    }

    public Task<int> InsertAsync(string username, string passwordHash, int roleId, CancellationToken ct = default)
    {
        return _db.ExecuteInsertAsync(
            "INSERT INTO Users (Username, PasswordHash, RoleId, IsActive, CreatedAt) VALUES (@Username, @Hash, @RoleId, 1, SYSDATETIME())",
            new[] { Sql.NVar("@Username", username, 50), Sql.NVar("@Hash", passwordHash, 100), Sql.Int("@RoleId", roleId) }, ct);
    }

    public async Task DeleteAsync(int userId, CancellationToken ct = default)
    {
        await _db.ExecuteNonQueryAsync("DELETE FROM Users WHERE Id = @Id", new[] { Sql.Int("@Id", userId) }, ct);
    }
}
