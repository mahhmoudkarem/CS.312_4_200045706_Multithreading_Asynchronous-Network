using System.Text.RegularExpressions;

namespace StudentManagementSystem.Services.Validation;

public static class DepartmentValidator
{
    private static readonly Regex CodeRegex = new(@"^[A-Za-z0-9]{2,10}$", RegexOptions.Compiled);

    public static OperationResult Validate(DepartmentInput input)
    {
        input.Name = (input.Name ?? string.Empty).Trim();
        input.Code = (input.Code ?? string.Empty).Trim().ToUpperInvariant();
        input.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

        var result = new OperationResult();

        if (input.Name.Length == 0)
            result.AddField(nameof(DepartmentInput.Name), "Department name is required.");
        else if (input.Name.Length > 100)
            result.AddField(nameof(DepartmentInput.Name), "Department name must not exceed 100 characters.");

        if (input.Code.Length == 0)
            result.AddField(nameof(DepartmentInput.Code), "Department code is required.");
        else if (!CodeRegex.IsMatch(input.Code))
            result.AddField(nameof(DepartmentInput.Code), "Department code must be 2-10 letters or digits.");

        if (input.FacultyId <= 0)
            result.AddField(nameof(DepartmentInput.FacultyId), "Faculty must be selected.");

        if (input.Description != null && input.Description.Length > 500)
            result.AddField(nameof(DepartmentInput.Description), "Description must not exceed 500 characters.");

        return result;
    }
}
