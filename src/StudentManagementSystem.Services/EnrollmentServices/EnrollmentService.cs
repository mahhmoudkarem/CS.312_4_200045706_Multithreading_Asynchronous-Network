namespace StudentManagementSystem.Services.EnrollmentServices;

public sealed class EnrollmentService : IEnrollmentService
{
    private readonly IEnrollmentRepository _enrollments;
    private readonly IStudentRepository _students;
    private readonly ICourseRepository _courses;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _current;
    private readonly AcademicSettings _academic;

    public EnrollmentService(
        IEnrollmentRepository enrollments,
        IStudentRepository students,
        ICourseRepository courses,
        IUnitOfWork uow,
        ICurrentUserService current,
        AcademicSettings academic)
    {
        _enrollments = enrollments;
        _students = students;
        _courses = courses;
        _uow = uow;
        _current = current;
        _academic = academic;
    }

    public async Task<IReadOnlyList<EnrollmentDto>> SearchAsync(EnrollmentFilter filter, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return await _enrollments.SearchAsync(filter, ct);
    }

    public async Task<IReadOnlyList<EnrollmentDto>> GetStudentEnrollmentsAsync(int studentDbId, CancellationToken ct = default)
    {
        _current.EnsureCanAccessStudent(studentDbId);
        return await _enrollments.GetByStudentAsync(studentDbId, ct);
    }

    public async Task<IReadOnlyList<CourseDto>> GetAvailableCoursesAsync(int studentDbId, CancellationToken ct = default)
    {
        _current.EnsureCanAccessStudent(studentDbId);

        var student = await _students.GetByIdAsync(studentDbId, ct);
        if (student == null)
            return new List<CourseDto>();

        return await _courses.GetAvailableForStudentAsync(
            studentDbId, student.DepartmentId, student.AcademicYear, _academic.CurrentSemester, ct);
    }

    public async Task<OperationResult> EnrollAsync(int studentDbId, int courseId, CancellationToken ct = default)
    {
        _current.EnsureCanAccessStudent(studentDbId);

        var student = await _students.GetByIdAsync(studentDbId, ct);
        if (student == null)
            return OperationResult.Failure("Student not found.");

        var course = await _courses.GetByIdAsync(courseId, ct);
        if (course == null)
            return OperationResult.Failure("The selected course no longer exists.");

        if (student.Status != StudentStatus.Active)
            return OperationResult.Failure($"Only active students can enroll in courses (current status: {student.Status}).");

        if (course.DepartmentId != student.DepartmentId)
            return OperationResult.Failure("This course belongs to a different department than the student's department.");

        if (course.AcademicYear != student.AcademicYear)
            return OperationResult.Failure($"This course is for academic year {course.AcademicYear}, but the student is in year {student.AcademicYear}.");

        if (course.Semester != _academic.CurrentSemester)
            return OperationResult.Failure($"This course is offered in the {course.Semester} semester. Enrollment is currently open for the {_academic.CurrentSemester} semester only.");

        if (await _enrollments.ExistsAsync(studentDbId, courseId, ct))
            return OperationResult.Failure("The student is already enrolled in this course.");

        try
        {
            await _enrollments.InsertAsync(studentDbId, courseId, ct);
        }
        catch (Exception ex) when (_uow.IsUniqueConstraintViolation(ex))
        {
            return OperationResult.Failure("The student is already enrolled in this course.");
        }

        return OperationResult.Success();
    }

    public async Task<OperationResult> RemoveAsync(int enrollmentId, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var deleted = await _enrollments.DeleteAsync(enrollmentId, ct);
        return deleted ? OperationResult.Success() : OperationResult.Failure("The enrollment no longer exists.");
    }

    public async Task<OperationResult> SetGradeAsync(int enrollmentId, decimal? grade, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        if (grade.HasValue && (grade.Value < 0 || grade.Value > 100))
            return OperationResult.Failure("Grade must be between 0 and 100.");

        var status = grade == null
            ? EnrollmentStatus.Enrolled
            : grade.Value >= AcademicRules.PassMark ? EnrollmentStatus.Completed : EnrollmentStatus.Failed;

        var updated = await _enrollments.SetGradeAsync(enrollmentId, grade, status, ct);
        return updated ? OperationResult.Success() : OperationResult.Failure("The enrollment no longer exists.");
    }
}
