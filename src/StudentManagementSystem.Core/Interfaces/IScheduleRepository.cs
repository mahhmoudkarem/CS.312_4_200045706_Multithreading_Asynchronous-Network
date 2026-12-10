using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IScheduleRepository
{
    Task<List<ScheduleDto>> SearchAsync(ScheduleFilter filter, CancellationToken ct = default);
    Task<List<ScheduleDto>> GetStudentTimetableAsync(int studentId, CancellationToken ct = default);
    Task<ScheduleInput?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ScheduleConflict?> FindRoomConflictAsync(ScheduleInput input, int excludeId, CancellationToken ct = default);
    Task<ScheduleConflict?> FindInstructorConflictAsync(ScheduleInput input, int excludeId, CancellationToken ct = default);
    Task<int> InsertAsync(ScheduleInput input, CancellationToken ct = default);
    Task<bool> UpdateAsync(int id, ScheduleInput input, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
