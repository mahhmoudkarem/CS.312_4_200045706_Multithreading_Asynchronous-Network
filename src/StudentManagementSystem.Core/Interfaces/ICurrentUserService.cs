using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface ICurrentUserService
{
    CurrentUserInfo? User { get; }
    bool IsAuthenticated { get; }
    bool IsAdmin { get; }
    bool IsStudent { get; }
    int? StudentDbId { get; }

    void SignIn(CurrentUserInfo user);
    void SignOut();

    /// <summary>Throws UnauthorizedAccessException unless the signed-in user is an Admin.</summary>
    void EnsureAdmin();

    /// <summary>Admins can access any student; a student can only access their own record.</summary>
    void EnsureCanAccessStudent(int studentDbId);
}
