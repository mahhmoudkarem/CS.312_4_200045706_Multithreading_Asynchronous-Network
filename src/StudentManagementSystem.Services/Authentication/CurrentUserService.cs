namespace StudentManagementSystem.Services.Authentication;

public sealed class CurrentUserService : ICurrentUserService
{
    private CurrentUserInfo? _user;

    public CurrentUserInfo? User => _user;
    public bool IsAuthenticated => _user != null;
    public bool IsAdmin => _user?.Role == AppRoles.Admin;
    public bool IsStudent => _user?.Role == AppRoles.Student;
    public int? StudentDbId => _user?.StudentDbId;

    public void SignIn(CurrentUserInfo user) => _user = user;

    public void SignOut() => _user = null;

    public void EnsureAdmin()
    {
        if (!IsAdmin)
            throw new UnauthorizedAccessException("This action requires administrator privileges.");
    }

    public void EnsureCanAccessStudent(int studentDbId)
    {
        if (IsAdmin)
            return;
        if (IsStudent && _user!.StudentDbId == studentDbId)
            return;
        throw new UnauthorizedAccessException("You are not allowed to access this student's data.");
    }
}
