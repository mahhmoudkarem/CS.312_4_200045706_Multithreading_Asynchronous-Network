using StudentManagementSystem.Core.DTOs;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Interfaces;

public interface IEnrollmentRepository
{
    Task<List<EnrollmentDto>> SearchAsync(EnrollmentFilter filter, CancellationToken ct = default);
    Task<List<EnrollmentDto>> GetByStudentAsync(int studentId, CancellationToken ct = default);
    Task<bool> ExistsAsync(int studentId, int courseId, CancellationToken ct = default);
    Task<int> InsertAsync(int studentId, int courseId, CancellationToken ct = default);

    /// <summary>Returns false when no row with this Id exists.</summary>
    Task<bool> DeleteAsync(int enrollmentId, CancellationToken ct = default);

    /// <summary>Returns false when no row with this Id exists.</summary>
    Task<bool> SetGradeAsync(int enrollmentId, decimal? grade, EnrollmentStatus status, CancellationToken ct = default);
}
