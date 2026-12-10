using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.Services.Authentication;

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUserService _current;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository users,
        IPasswordHasher hasher,
        ICurrentUserService current,
        ILogger<AuthService> logger)
    {
        _users = users;
        _hasher = hasher;
        _current = current;
        _logger = logger;
    }

    public async Task<OperationResult<CurrentUserInfo>> LoginAsync(string username, string password, string role, CancellationToken ct = default)
    {
        var result = new OperationResult<CurrentUserInfo>();
        username = (username ?? string.Empty).Trim();

        if (username.Length == 0)
            result.AddField("Username", role == AppRoles.Student ? "Student ID is required." : "Username is required.");
        if (string.IsNullOrEmpty(password))
            result.AddField("Password", "Password is required.");
        if (!result.Succeeded)
            return result;

        var user = await _users.FindForLoginAsync(username, role, ct);

        // Same message for every failure so that valid usernames cannot be discovered.
        if (user == null || !user.IsActive || !_hasher.Verify(password, user.PasswordHash))
        {
            _logger.LogWarning("Failed login attempt for role {Role}.", role);
            result.AddError("Invalid credentials. Please check your login details and try again.");
            return result;
        }

        await _users.UpdateLastLoginAsync(user.UserId, ct);

        var info = new CurrentUserInfo
        {
            UserId = user.UserId,
            Username = user.Username,
            Role = user.RoleName,
            StudentDbId = user.StudentDbId,
            DisplayName = user.StudentName ?? "Administrator"
        };

        _current.SignIn(info);
        result.Value = info;
        return result;
    }

    public void Logout() => _current.SignOut();

    public async Task<OperationResult> ChangePasswordAsync(string currentPassword, string newPassword, string confirmPassword, CancellationToken ct = default)
    {
        var result = new OperationResult();
        if (!_current.IsAuthenticated)
            throw new UnauthorizedAccessException("You must be signed in.");

        if (string.IsNullOrEmpty(currentPassword))
            result.AddField("CurrentPassword", "Current password is required.");

        var policyError = PasswordPolicy.Check(newPassword);
        if (policyError != null)
            result.AddField("NewPassword", policyError);
        else if (newPassword != confirmPassword)
            result.AddField("ConfirmPassword", "Confirm password does not match the new password.");

        if (!result.Succeeded)
            return result;

        var userId = _current.User!.UserId;
        var storedHash = await _users.GetPasswordHashAsync(userId, ct);
        if (storedHash == null || !_hasher.Verify(currentPassword, storedHash))
        {
            result.AddField("CurrentPassword", "Current password is incorrect.");
            return result;
        }

        await _users.UpdatePasswordHashAsync(userId, _hasher.Hash(newPassword), ct);
        return result;
    }
}
