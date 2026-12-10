using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IDashboardRepository
{
    Task<DashboardCounts> GetCountsAsync(CancellationToken ct = default);
    Task<List<ChartItem>> GetStudentsByDepartmentAsync(CancellationToken ct = default);
    Task<List<ChartItem>> GetStudentsByYearAsync(CancellationToken ct = default);
    Task<List<StudentListDto>> GetRecentRegistrationsAsync(int count, CancellationToken ct = default);
    Task<List<EnrollmentSummary>> GetEnrollmentSummaryAsync(int studentId, CancellationToken ct = default);
}
