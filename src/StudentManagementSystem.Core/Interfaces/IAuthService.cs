using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IAuthService
{
    /// <param name="username">Admin username, or the generated Student ID for students.</param>
    /// <param name="role">AppRoles.Admin or AppRoles.Student.</param>
    Task<OperationResult<CurrentUserInfo>> LoginAsync(string username, string password, string role, CancellationToken ct = default);

    void Logout();

    Task<OperationResult> ChangePasswordAsync(string currentPassword, string newPassword, string confirmPassword, CancellationToken ct = default);
}
