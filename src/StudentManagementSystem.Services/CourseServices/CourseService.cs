using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.Services.CourseServices;

public sealed class CourseService : ICourseService
{
    private readonly ICourseRepository _courses;
    private readonly IDepartmentRepository _departments;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _current;

    public CourseService(
        ICourseRepository courses,
        IDepartmentRepository departments,
        IUnitOfWork uow,
        ICurrentUserService current)
    {
        _courses = courses;
        _departments = departments;
        _uow = uow;
        _current = current;
    }

    public async Task<IReadOnlyList<CourseDto>> SearchAsync(CourseFilter filter, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return await _courses.SearchAsync(filter, ct);
    }

    public async Task<IReadOnlyList<LookupItem>> GetLookupAsync(CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return await _courses.GetLookupAsync(ct);
    }

    public async Task<CourseInput?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var c = await _courses.GetByIdAsync(id, ct);
        return c == null ? null : new CourseInput
        {
            CourseCode = c.CourseCode,
            CourseName = c.CourseName,
            Description = c.Description,
            CreditHours = c.CreditHours,
            DepartmentId = c.DepartmentId,
            AcademicYear = c.AcademicYear,
            Semester = c.Semester,
            InstructorName = c.InstructorName
        };
    }

    public async Task<OperationResult> CreateAsync(CourseInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = CourseValidator.Validate(input);
        await CheckRelationsAndUniquenessAsync(input, null, result, ct);
        if (!result.Succeeded)
            return result;

        try
        {
            await _courses.InsertAsync(input, ct);
        }
        catch (Exception ex) when (_uow.IsUniqueConstraintViolation(ex))
        {
            result.AddField(nameof(CourseInput.CourseCode), "A course with this code already exists.");
        }
        return result;
    }

    public async Task<OperationResult> UpdateAsync(int id, CourseInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = CourseValidator.Validate(input);
        await CheckRelationsAndUniquenessAsync(input, id, result, ct);
        if (!result.Succeeded)
            return result;

        var existing = await _courses.GetByIdAsync(id, ct);
        if (existing == null)
            return OperationResult.Failure("The course no longer exists.");

        // Changing department / year / semester would invalidate existing enrollments.
        var changesEligibility = existing.DepartmentId != input.DepartmentId
                                 || existing.AcademicYear != input.AcademicYear
                                 || existing.Semester != input.Semester;
        if (changesEligibility && await _courses.CountEnrollmentsAsync(id, ct) > 0)
        {
            result.AddError("The department, academic year and semester cannot be changed while students are enrolled in this course.");
            return result;
        }

        try
        {
            await _courses.UpdateAsync(id, input, ct);
        }
        catch (Exception ex) when (_uow.IsUniqueConstraintViolation(ex))
        {
            result.AddField(nameof(CourseInput.CourseCode), "A course with this code already exists.");
        }
        return result;
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        if (await _courses.GetByIdAsync(id, ct) == null)
            return OperationResult.Failure("The course no longer exists.");

        var enrolled = await _courses.CountEnrollmentsAsync(id, ct);
        if (enrolled > 0)
            return OperationResult.Failure($"This course has {enrolled} enrollment record(s) and cannot be deleted.");

        try
        {
            await _courses.DeleteAsync(id, ct); // its schedules are removed by ON DELETE CASCADE
        }
        catch (Exception ex) when (_uow.IsForeignKeyViolation(ex))
        {
            return OperationResult.Failure("The course is still referenced by other records and cannot be deleted.");
        }
        return OperationResult.Success();
    }

    private async Task CheckRelationsAndUniquenessAsync(CourseInput input, int? excludeId, OperationResult result, CancellationToken ct)
    {
        if (input.DepartmentId > 0 && await _departments.GetByIdAsync(input.DepartmentId, ct) == null)
            result.AddField(nameof(CourseInput.DepartmentId), "The selected department does not exist.");

        if (input.CourseCode.Length > 0 && !result.FieldErrors.ContainsKey(nameof(CourseInput.CourseCode))
            && await _courses.CodeExistsAsync(input.CourseCode, excludeId, ct))
            result.AddField(nameof(CourseInput.CourseCode), "A course with this code already exists.");
    }
}
