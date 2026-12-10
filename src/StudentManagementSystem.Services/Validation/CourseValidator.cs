using System.Text.RegularExpressions;

namespace StudentManagementSystem.Services.Validation;

public static class CourseValidator
{
    private static readonly Regex CodeRegex = new(@"^[A-Za-z0-9\-]{2,20}$", RegexOptions.Compiled);

    public static OperationResult Validate(CourseInput input)
    {
        input.CourseCode = (input.CourseCode ?? string.Empty).Trim().ToUpperInvariant();
        input.CourseName = (input.CourseName ?? string.Empty).Trim();
        input.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
        input.InstructorName = string.IsNullOrWhiteSpace(input.InstructorName) ? null : input.InstructorName.Trim();

        var result = new OperationResult();

        if (input.CourseCode.Length == 0)
            result.AddField(nameof(CourseInput.CourseCode), "Course code is required.");
        else if (!CodeRegex.IsMatch(input.CourseCode))
            result.AddField(nameof(CourseInput.CourseCode), "Course code must be 2-20 letters, digits or dashes (no spaces).");

        if (input.CourseName.Length == 0)
            result.AddField(nameof(CourseInput.CourseName), "Course name is required.");
        else if (input.CourseName.Length > 150)
            result.AddField(nameof(CourseInput.CourseName), "Course name must not exceed 150 characters.");

        if (input.CreditHours < AcademicRules.MinCreditHours || input.CreditHours > AcademicRules.MaxCreditHours)
            result.AddField(nameof(CourseInput.CreditHours), $"Credit hours must be between {AcademicRules.MinCreditHours} and {AcademicRules.MaxCreditHours}.");

        if (input.DepartmentId <= 0)
            result.AddField(nameof(CourseInput.DepartmentId), "Department is required.");

        if (input.AcademicYear < AcademicRules.MinAcademicYear || input.AcademicYear > AcademicRules.MaxAcademicYear)
            result.AddField(nameof(CourseInput.AcademicYear), $"Academic year must be between {AcademicRules.MinAcademicYear} and {AcademicRules.MaxAcademicYear}.");

        if (!Enum.IsDefined(typeof(Semester), input.Semester))
            result.AddField(nameof(CourseInput.Semester), "Semester is not valid.");

        if (input.Description != null && input.Description.Length > 500)
            result.AddField(nameof(CourseInput.Description), "Description must not exceed 500 characters.");

        if (input.InstructorName != null && input.InstructorName.Length > 100)
            result.AddField(nameof(CourseInput.InstructorName), "Instructor name must not exceed 100 characters.");

        return result;
    }
}
