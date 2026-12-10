using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface ICourseService
{
    Task<IReadOnlyList<CourseDto>> SearchAsync(CourseFilter filter, CancellationToken ct = default);
    Task<IReadOnlyList<LookupItem>> GetLookupAsync(CancellationToken ct = default);
    Task<CourseInput?> GetForEditAsync(int id, CancellationToken ct = default);
    Task<OperationResult> CreateAsync(CourseInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, CourseInput input, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default);
}
