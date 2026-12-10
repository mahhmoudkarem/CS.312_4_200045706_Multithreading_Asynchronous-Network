using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.Services.DepartmentServices;

public sealed class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departments;
    private readonly IStudentRepository _students;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _current;

    public DepartmentService(
        IDepartmentRepository departments,
        IStudentRepository students,
        IUnitOfWork uow,
        ICurrentUserService current)
    {
        _departments = departments;
        _students = students;
        _uow = uow;
        _current = current;
    }

    // Public lookups: used by the registration form before anyone is signed in.
    public async Task<IReadOnlyList<LookupItem>> GetFacultiesAsync(CancellationToken ct = default) =>
        await _departments.GetFacultiesAsync(ct);

    public async Task<IReadOnlyList<LookupItem>> GetDepartmentLookupAsync(int? facultyId, CancellationToken ct = default) =>
        await _departments.GetDepartmentLookupAsync(facultyId, ct);

    public async Task<IReadOnlyList<DepartmentDto>> SearchAsync(string? text, int? facultyId, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return await _departments.SearchAsync(text, facultyId, ct);
    }

    public Task<DepartmentInput?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return _departments.GetByIdAsync(id, ct);
    }

    public async Task<OperationResult> CreateAsync(DepartmentInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = DepartmentValidator.Validate(input);
        await CheckUniquenessAsync(input, null, result, ct);
        if (!result.Succeeded)
            return result;

        try
        {
            await _departments.InsertAsync(input, ct);
        }
        catch (Exception ex) when (_uow.IsUniqueConstraintViolation(ex))
        {
            result.AddError("A department with the same name or code already exists in this faculty.");
        }
        return result;
    }

    public async Task<OperationResult> UpdateAsync(int id, DepartmentInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = DepartmentValidator.Validate(input);
        await CheckUniquenessAsync(input, id, result, ct);
        if (!result.Succeeded)
            return result;

        var existing = await _departments.GetByIdAsync(id, ct);
        if (existing == null)
            return OperationResult.Failure("The department no longer exists.");

        // Moving a department to another faculty would make its students inconsistent.
        if (existing.FacultyId != input.FacultyId && await _departments.CountStudentsAsync(id, ct) > 0)
        {
            result.AddField(nameof(DepartmentInput.FacultyId), "The faculty cannot be changed while the department has students.");
            return result;
        }

        try
        {
            await _departments.UpdateAsync(id, input, ct);
        }
        catch (Exception ex) when (_uow.IsUniqueConstraintViolation(ex))
        {
            result.AddError("A department with the same name or code already exists in this faculty.");
        }
        return result;
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        if (await _departments.GetByIdAsync(id, ct) == null)
            return OperationResult.Failure("The department no longer exists.");

        var students = await _departments.CountStudentsAsync(id, ct);
        var courses = await _departments.CountCoursesAsync(id, ct);
        if (students > 0 || courses > 0)
        {
            return OperationResult.Failure(
                $"This department cannot be deleted because it has {students} student(s) and {courses} course(s) associated with it.");
        }

        try
        {
            await _departments.DeleteAsync(id, ct);
        }
        catch (Exception ex) when (_uow.IsForeignKeyViolation(ex))
        {
            return OperationResult.Failure("The department is still referenced by other records and cannot be deleted.");
        }
        return OperationResult.Success();
    }

    public async Task<IReadOnlyList<StudentListDto>> GetStudentsAsync(int departmentId, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return await _students.GetByDepartmentAsync(departmentId, ct);
    }

    private async Task CheckUniquenessAsync(DepartmentInput input, int? excludeId, OperationResult result, CancellationToken ct)
    {
        if (input.FacultyId <= 0)
            return;

        if (!await _departments.FacultyExistsAsync(input.FacultyId, ct))
        {
            result.AddField(nameof(DepartmentInput.FacultyId), "The selected faculty does not exist.");
            return;
        }

        if (input.Name.Length > 0 && !result.FieldErrors.ContainsKey(nameof(DepartmentInput.Name))
            && await _departments.NameExistsAsync(input.FacultyId, input.Name, excludeId, ct))
            result.AddField(nameof(DepartmentInput.Name), "A department with this name already exists in the faculty.");

        if (input.Code.Length > 0 && !result.FieldErrors.ContainsKey(nameof(DepartmentInput.Code))
            && await _departments.CodeExistsAsync(input.FacultyId, input.Code, excludeId, ct))
            result.AddField(nameof(DepartmentInput.Code), "A department with this code already exists in the faculty.");
    }
}
