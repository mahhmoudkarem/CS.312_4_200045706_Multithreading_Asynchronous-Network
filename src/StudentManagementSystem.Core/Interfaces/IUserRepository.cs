using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IUserRepository
{
    Task<UserAuthRecord?> FindForLoginAsync(string username, string role, CancellationToken ct = default);
    Task UpdateLastLoginAsync(int userId, CancellationToken ct = default);
    Task<string?> GetPasswordHashAsync(int userId, CancellationToken ct = default);
    Task UpdatePasswordHashAsync(int userId, string passwordHash, CancellationToken ct = default);
    Task<int?> GetRoleIdAsync(string roleName, CancellationToken ct = default);
    Task<int> InsertAsync(string username, string passwordHash, int roleId, CancellationToken ct = default);
    Task DeleteAsync(int userId, CancellationToken ct = default);
}
