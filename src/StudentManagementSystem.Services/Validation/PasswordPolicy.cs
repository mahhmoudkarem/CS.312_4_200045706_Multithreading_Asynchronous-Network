namespace StudentManagementSystem.Services.Validation;

public static class PasswordPolicy
{
    public const int MinLength = 8;

    /// <summary>Returns an error message, or null when the password meets the minimum requirements.</summary>
    public static string? Check(string? password)
    {
        if (string.IsNullOrEmpty(password))
            return "Password is required.";
        if (password.Length < MinLength)
            return $"Password must be at least {MinLength} characters.";
        if (password.Length > 64)
            return "Password must not exceed 64 characters.";
        if (!password.Any(char.IsUpper))
            return "Password must contain at least one uppercase letter.";
        if (!password.Any(char.IsLower))
            return "Password must contain at least one lowercase letter.";
        if (!password.Any(char.IsDigit))
            return "Password must contain at least one digit.";
        return null;
    }
}
