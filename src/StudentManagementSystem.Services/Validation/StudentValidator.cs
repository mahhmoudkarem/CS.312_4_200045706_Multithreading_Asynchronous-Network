using System.Text.RegularExpressions;

namespace StudentManagementSystem.Services.Validation;

public static class StudentValidator
{
    private static readonly Regex NameRegex = new(@"^[\p{L}\p{M}][\p{L}\p{M}\s'.\-]*$", RegexOptions.Compiled);
    private static readonly Regex NationalIdRegex = new(@"^\d{14}$", RegexOptions.Compiled);
    private static readonly Regex PhoneRegex = new(@"^\+?\d{8,15}$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly Regex SpacesRegex = new(@"\s+", RegexOptions.Compiled);

    /// <summary>Trims and normalizes the input in place.</summary>
    public static void Normalize(StudentInput input)
    {
        input.FullName = SpacesRegex.Replace((input.FullName ?? string.Empty).Trim(), " ");
        input.NationalId = (input.NationalId ?? string.Empty).Trim();
        input.PhoneNumber = (input.PhoneNumber ?? string.Empty).Replace(" ", "").Replace("-", "").Trim();
        input.Email = (input.Email ?? string.Empty).Trim();
        input.Address = (input.Address ?? string.Empty).Trim();
    }

    public static OperationResult Validate(StudentInput input, AcademicSettings settings, bool requirePassword)
    {
        Normalize(input);
        var result = new OperationResult();

        // Full name
        if (input.FullName.Length == 0)
            result.AddField(nameof(StudentInput.FullName), "Full name is required.");
        else if (input.FullName.Length < 3 || input.FullName.Length > 150)
            result.AddField(nameof(StudentInput.FullName), "Full name must be between 3 and 150 characters.");
        else if (!NameRegex.IsMatch(input.FullName))
            result.AddField(nameof(StudentInput.FullName), "Full name contains invalid characters.");

        // National ID
        if (input.NationalId.Length == 0)
            result.AddField(nameof(StudentInput.NationalId), "National ID is required.");
        else if (!NationalIdRegex.IsMatch(input.NationalId))
            result.AddField(nameof(StudentInput.NationalId), "National ID must contain exactly 14 digits.");

        // Date of birth
        var today = DateTime.Today;
        if (input.DateOfBirth.Date > today)
            result.AddField(nameof(StudentInput.DateOfBirth), "Date of birth cannot be in the future.");
        else if (input.DateOfBirth.Year < 1920)
            result.AddField(nameof(StudentInput.DateOfBirth), "Date of birth is not valid.");
        else if (CalculateAge(input.DateOfBirth, today) < settings.MinimumRegistrationAge)
            result.AddField(nameof(StudentInput.DateOfBirth), $"Student must be at least {settings.MinimumRegistrationAge} years old.");

        if (!Enum.IsDefined(typeof(Gender), input.Gender))
            result.AddField(nameof(StudentInput.Gender), "Gender is required.");

        // Phone
        if (input.PhoneNumber.Length == 0)
            result.AddField(nameof(StudentInput.PhoneNumber), "Phone number is required.");
        else if (!PhoneRegex.IsMatch(input.PhoneNumber))
            result.AddField(nameof(StudentInput.PhoneNumber), "Phone number must contain 8 to 15 digits (an optional leading + is allowed).");

        // Email
        if (input.Email.Length == 0)
            result.AddField(nameof(StudentInput.Email), "Email is required.");
        else if (input.Email.Length > 150 || !EmailRegex.IsMatch(input.Email))
            result.AddField(nameof(StudentInput.Email), "Email format is not valid.");

        // Address
        if (input.Address.Length == 0)
            result.AddField(nameof(StudentInput.Address), "Address is required.");
        else if (input.Address.Length > 250)
            result.AddField(nameof(StudentInput.Address), "Address must not exceed 250 characters.");

        if (input.FacultyId <= 0)
            result.AddField(nameof(StudentInput.FacultyId), "Faculty must be selected.");
        if (input.DepartmentId <= 0)
            result.AddField(nameof(StudentInput.DepartmentId), "Department must be selected.");

        if (input.AcademicYear < AcademicRules.MinAcademicYear || input.AcademicYear > AcademicRules.MaxAcademicYear)
            result.AddField(nameof(StudentInput.AcademicYear), $"Academic year must be between {AcademicRules.MinAcademicYear} and {AcademicRules.MaxAcademicYear}.");

        if (!Enum.IsDefined(typeof(StudentStatus), input.Status))
            result.AddField(nameof(StudentInput.Status), "Status is not valid.");

        // Password
        var hasPassword = !string.IsNullOrEmpty(input.Password);
        if (requirePassword || hasPassword)
        {
            var passwordError = PasswordPolicy.Check(input.Password);
            if (passwordError != null)
                result.AddField(nameof(StudentInput.Password), passwordError);
            else if (input.Password != input.ConfirmPassword)
                result.AddField(nameof(StudentInput.ConfirmPassword), "Confirm password does not match the password.");
        }

        return result;
    }

    public static OperationResult ValidateContact(ContactUpdateInput input)
    {
        input.PhoneNumber = (input.PhoneNumber ?? string.Empty).Replace(" ", "").Replace("-", "").Trim();
        input.Email = (input.Email ?? string.Empty).Trim();
        input.Address = (input.Address ?? string.Empty).Trim();

        var result = new OperationResult();
        if (!PhoneRegex.IsMatch(input.PhoneNumber))
            result.AddField(nameof(ContactUpdateInput.PhoneNumber), "Phone number must contain 8 to 15 digits (an optional leading + is allowed).");
        if (input.Email.Length > 150 || !EmailRegex.IsMatch(input.Email))
            result.AddField(nameof(ContactUpdateInput.Email), "Email format is not valid.");
        if (input.Address.Length == 0 || input.Address.Length > 250)
            result.AddField(nameof(ContactUpdateInput.Address), "Address is required (max 250 characters).");
        return result;
    }

    public static int CalculateAge(DateTime dateOfBirth, DateTime today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth.Date > today.AddYears(-age))
            age--;
        return age;
    }
}
