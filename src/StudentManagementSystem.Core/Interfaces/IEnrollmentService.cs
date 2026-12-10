using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IEnrollmentService
{
    Task<IReadOnlyList<EnrollmentDto>> SearchAsync(EnrollmentFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<CourseDto>> GetAvailableCoursesAsync(int studentDbId, CancellationToken ct = default);
    Task<IReadOnlyList<EnrollmentDto>> GetStudentEnrollmentsAsync(int studentDbId, CancellationToken ct = default);
    Task<OperationResult> EnrollAsync(int studentDbId, int courseId, CancellationToken ct = default);
    Task<OperationResult> RemoveAsync(int enrollmentId, CancellationToken ct = default);
    Task<OperationResult> SetGradeAsync(int enrollmentId, decimal? grade, CancellationToken ct = default);
}
