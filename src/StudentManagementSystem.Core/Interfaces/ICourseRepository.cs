using StudentManagementSystem.Core.DTOs;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Interfaces;

public interface ICourseRepository
{
    Task<List<CourseDto>> SearchAsync(CourseFilter filter, CancellationToken ct = default);
    Task<List<LookupItem>> GetLookupAsync(CancellationToken ct = default);
    Task<CourseRecord?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(string courseCode, int? excludeId, CancellationToken ct = default);
    Task<int> InsertAsync(CourseInput input, CancellationToken ct = default);
    Task UpdateAsync(int id, CourseInput input, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<int> CountEnrollmentsAsync(int courseId, CancellationToken ct = default);
    Task<List<CourseDto>> GetAvailableForStudentAsync(int studentId, int departmentId, int academicYear, Semester semester, CancellationToken ct = default);
}
