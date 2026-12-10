using System.Data;
using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.Services.StudentServices;

public sealed class StudentService : IStudentService
{
    private readonly IStudentRepository _students;
    private readonly IUserRepository _users;
    private readonly IDepartmentRepository _departments;
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    private readonly ICurrentUserService _current;
    private readonly AcademicSettings _academic;
    private readonly ILogger<StudentService> _logger;

    public StudentService(
        IStudentRepository students,
        IUserRepository users,
        IDepartmentRepository departments,
        IUnitOfWork uow,
        IPasswordHasher hasher,
        ICurrentUserService current,
        AcademicSettings academic,
        ILogger<StudentService> logger)
    {
        _students = students;
        _users = users;
        _departments = departments;
        _uow = uow;
        _hasher = hasher;
        _current = current;
        _academic = academic;
        _logger = logger;
    }

    // ------------------------------------------------------------------ queries

    public async Task<IReadOnlyList<StudentListDto>> SearchAsync(StudentSearchFilter filter, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return await _students.SearchAsync(filter, ct);
    }

    public Task<DataTable> SearchTableAsync(StudentSearchFilter filter, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return _students.SearchTableAsync(filter, ct);
    }

    public Task<StudentListDto?> FindByStudentCodeAsync(string studentCode, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        var code = (studentCode ?? string.Empty).Trim();
        if (code.Length == 0)
            return Task.FromResult<StudentListDto?>(null);

        return _students.FindByCodeAsync(code, ct);
    }

    public async Task<StudentDetailsDto?> GetDetailsAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureCanAccessStudent(id);

        var student = await _students.GetByIdAsync(id, ct);
        if (student == null)
            return null;

        var active = await _students.CountActiveEnrollmentsAsync(id, ct);

        return new StudentDetailsDto
        {
            Id = student.Id,
            StudentId = student.StudentId,
            FullName = student.FullName,
            MaskedNationalId = Mask(student.NationalId),
            DateOfBirth = student.DateOfBirth,
            Gender = student.Gender,
            PhoneNumber = student.PhoneNumber,
            Email = student.Email,
            Address = student.Address,
            Faculty = student.FacultyName,
            Department = student.DepartmentName,
            AcademicYear = student.AcademicYear,
            EnrollmentDate = student.EnrollmentDate,
            Status = student.Status,
            ActiveEnrollments = active,
            CreatedAt = student.CreatedAt,
            UpdatedAt = student.UpdatedAt
        };
    }

    public async Task<StudentInput?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var s = await _students.GetByIdAsync(id, ct);
        if (s == null)
            return null;

        return new StudentInput
        {
            FullName = s.FullName,
            NationalId = s.NationalId,
            DateOfBirth = s.DateOfBirth,
            Gender = s.Gender,
            PhoneNumber = s.PhoneNumber,
            Email = s.Email,
            Address = s.Address,
            FacultyId = s.FacultyId,
            DepartmentId = s.DepartmentId,
            AcademicYear = s.AcademicYear,
            Status = s.Status
        };
    }

    public async Task<StudentDetailsDto?> GetMyProfileAsync(CancellationToken ct = default)
    {
        if (!_current.IsStudent || _current.StudentDbId == null)
            throw new UnauthorizedAccessException("Only students have a profile.");
        return await GetDetailsAsync(_current.StudentDbId.Value, ct);
    }

    // ------------------------------------------------------------------ commands

    public Task<OperationResult<string>> RegisterAsync(StudentInput input, CancellationToken ct = default)
    {
        // Self registration: always an active student, no admin approval required.
        input.Status = StudentStatus.Active;
        return CreateCoreAsync(input, ct);
    }

    public Task<OperationResult<string>> CreateAsync(StudentInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return CreateCoreAsync(input, ct);
    }

    public async Task<OperationResult> UpdateAsync(int id, StudentInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = StudentValidator.Validate(input, _academic, requirePassword: false);
        await CheckRelationsAndUniquenessAsync(input, id, result, ct);
        if (!result.Succeeded)
            return result;

        var existing = await _students.GetByIdAsync(id, ct);
        if (existing == null)
            return OperationResult.Failure("The student no longer exists.");

        existing.FullName = input.FullName;
        existing.NationalId = input.NationalId;
        existing.DateOfBirth = input.DateOfBirth.Date;
        existing.Gender = input.Gender;
        existing.PhoneNumber = input.PhoneNumber;
        existing.Email = input.Email;
        existing.Address = input.Address;
        existing.FacultyId = input.FacultyId;
        existing.DepartmentId = input.DepartmentId;
        existing.AcademicYear = input.AcademicYear;
        existing.Status = input.Status;

        // Student row + (optionally) the login password are changed together or not at all.
        await _uow.BeginTransactionAsync(ct);
        try
        {
            await _students.UpdateAsync(existing, ct);
            if (!string.IsNullOrEmpty(input.Password))
                await _users.UpdatePasswordHashAsync(existing.UserId, _hasher.Hash(input.Password), ct);
            await _uow.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            await _uow.RollbackAsync(ct);
            if (_uow.IsUniqueConstraintViolation(ex))
            {
                result.AddField(nameof(StudentInput.NationalId), "A student with this National ID already exists.");
                return result;
            }
            throw;
        }

        return result;
    }

    public async Task<OperationResult> ChangeStatusAsync(int id, StudentStatus status, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        if (!Enum.IsDefined(typeof(StudentStatus), status))
            return OperationResult.Failure("Status is not valid.");

        if (await _students.GetByIdAsync(id, ct) == null)
            return OperationResult.Failure("The student no longer exists.");

        await _students.UpdateStatusAsync(id, status, ct);
        return OperationResult.Success();
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var student = await _students.GetByIdAsync(id, ct);
        if (student == null)
            return OperationResult.Failure("The student no longer exists.");

        var enrollmentCount = await _students.CountEnrollmentsAsync(id, ct);
        if (enrollmentCount > 0)
        {
            return OperationResult.Failure(
                $"This student has {enrollmentCount} enrollment record(s) and cannot be deleted. " +
                "Remove the enrollments first, or change the student's status instead.");
        }

        // The student row and its login account are deleted together or not at all.
        await _uow.BeginTransactionAsync(ct);
        try
        {
            await _students.DeleteAsync(id, ct);
            await _users.DeleteAsync(student.UserId, ct);
            await _uow.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            await _uow.RollbackAsync(ct);
            if (_uow.IsForeignKeyViolation(ex))
                return OperationResult.Failure("The student is still referenced by other records and cannot be deleted.");
            throw;
        }

        _logger.LogInformation("Student {StudentId} deleted.", student.StudentId);
        return OperationResult.Success();
    }

    public async Task<OperationResult> UpdateMyContactAsync(ContactUpdateInput input, CancellationToken ct = default)
    {
        if (!_current.IsStudent || _current.StudentDbId == null)
            throw new UnauthorizedAccessException("Only students can update their own profile.");

        var result = StudentValidator.ValidateContact(input);
        if (!result.Succeeded)
            return result;

        // Only contact fields are editable by the student; Student ID, National ID, status and
        // academic information can never be changed from here.
        var id = _current.StudentDbId.Value;
        if (await _students.GetByIdAsync(id, ct) == null)
            return OperationResult.Failure("Your student record could not be found.");

        await _students.UpdateContactAsync(id, input, ct);
        return result;
    }

    // ------------------------------------------------------------------ helpers

    private async Task<OperationResult<string>> CreateCoreAsync(StudentInput input, CancellationToken ct)
    {
        var result = new OperationResult<string>();
        result.Merge(StudentValidator.Validate(input, _academic, requirePassword: true));
        await CheckRelationsAndUniquenessAsync(input, null, result, ct);
        if (!result.Succeeded)
            return result;

        var roleId = await _users.GetRoleIdAsync(AppRoles.Student, ct)
                     ?? throw new InvalidOperationException("The Student role is missing from the database.");

        var code = await GenerateStudentCodeAsync(ct);
        var passwordHash = _hasher.Hash(input.Password!);
        var now = DateTime.Now;

        // Multi-step operation: the login account (Users) and the student row (Students) are saved in one
        // transaction. If the second INSERT fails, the first one is rolled back.
        await _uow.BeginTransactionAsync(ct);
        try
        {
            var userId = await _users.InsertAsync(code, passwordHash, roleId, ct);

            await _students.InsertAsync(new StudentRecord
            {
                StudentId = code,
                FullName = input.FullName,
                NationalId = input.NationalId,
                DateOfBirth = input.DateOfBirth.Date,
                Gender = input.Gender,
                PhoneNumber = input.PhoneNumber,
                Email = input.Email,
                Address = input.Address,
                FacultyId = input.FacultyId,
                DepartmentId = input.DepartmentId,
                AcademicYear = input.AcademicYear,
                Status = input.Status,
                EnrollmentDate = now,
                CreatedAt = now,
                UpdatedAt = now,
                UserId = userId
            }, ct);

            await _uow.CommitAsync(ct);
        }
        catch (Exception ex)
        {
            await _uow.RollbackAsync(ct);

            if (_uow.IsUniqueConstraintViolation(ex))
            {
                if (await _students.NationalIdExistsAsync(input.NationalId, null, ct))
                    result.AddField(nameof(StudentInput.NationalId), "A student with this National ID already exists.");
                else
                    result.AddError("Could not generate a unique Student ID. Please try again.");
                return result;
            }
            throw;
        }

        _logger.LogInformation("Student {StudentId} created.", code);
        result.Value = code;
        return result;
    }

    private async Task CheckRelationsAndUniquenessAsync(StudentInput input, int? excludeId, OperationResult result, CancellationToken ct)
    {
        if (input.FacultyId > 0 && input.DepartmentId > 0)
        {
            var department = await _departments.GetByIdAsync(input.DepartmentId, ct);
            if (department == null)
                result.AddField(nameof(StudentInput.DepartmentId), "The selected department does not exist.");
            else if (department.FacultyId != input.FacultyId)
                result.AddField(nameof(StudentInput.DepartmentId), "The selected department does not belong to the selected faculty.");
        }

        if (input.FacultyId > 0 && !await _departments.FacultyExistsAsync(input.FacultyId, ct))
            result.AddField(nameof(StudentInput.FacultyId), "The selected faculty does not exist.");

        if (input.NationalId.Length == 14 && !result.FieldErrors.ContainsKey(nameof(StudentInput.NationalId)))
        {
            if (await _students.NationalIdExistsAsync(input.NationalId, excludeId, ct))
                result.AddField(nameof(StudentInput.NationalId), "A student with this National ID already exists.");
        }
    }

    /// <summary>Student ID format: current year + 5 digit running number, e.g. 202600001.</summary>
    private async Task<string> GenerateStudentCodeAsync(CancellationToken ct)
    {
        var prefix = DateTime.Now.Year.ToString();
        var last = await _students.GetLastStudentCodeAsync(prefix, ct);

        var sequence = 0;
        if (last != null && int.TryParse(last.Substring(prefix.Length), out var parsed))
            sequence = parsed;

        return prefix + (sequence + 1).ToString("D5");
    }

    private static string Mask(string nationalId) =>
        nationalId.Length <= 4 ? nationalId : new string('*', nationalId.Length - 4) + nationalId.Substring(nationalId.Length - 4);
}
