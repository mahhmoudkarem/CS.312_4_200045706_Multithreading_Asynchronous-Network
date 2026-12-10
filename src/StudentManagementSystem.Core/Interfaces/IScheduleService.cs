using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IScheduleService
{
    Task<IReadOnlyList<ScheduleDto>> SearchAsync(ScheduleFilter filter, CancellationToken ct = default);
    Task<ScheduleInput?> GetForEditAsync(int id, CancellationToken ct = default);
    Task<OperationResult> CreateAsync(ScheduleInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, ScheduleInput input, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<ScheduleDto>> GetStudentTimetableAsync(int studentDbId, CancellationToken ct = default);
}
