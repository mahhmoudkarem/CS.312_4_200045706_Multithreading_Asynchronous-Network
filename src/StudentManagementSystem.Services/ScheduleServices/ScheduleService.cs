using StudentManagementSystem.Services.Validation;

namespace StudentManagementSystem.Services.ScheduleServices;

public sealed class ScheduleService : IScheduleService
{
    private readonly IScheduleRepository _schedules;
    private readonly ICourseRepository _courses;
    private readonly ICurrentUserService _current;

    public ScheduleService(
        IScheduleRepository schedules,
        ICourseRepository courses,
        ICurrentUserService current)
    {
        _schedules = schedules;
        _courses = courses;
        _current = current;
    }

    public async Task<IReadOnlyList<ScheduleDto>> SearchAsync(ScheduleFilter filter, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return SortByWeek(await _schedules.SearchAsync(filter, ct));
    }

    public async Task<IReadOnlyList<ScheduleDto>> GetStudentTimetableAsync(int studentDbId, CancellationToken ct = default)
    {
        _current.EnsureCanAccessStudent(studentDbId);
        return SortByWeek(await _schedules.GetStudentTimetableAsync(studentDbId, ct));
    }

    public Task<ScheduleInput?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();
        return _schedules.GetByIdAsync(id, ct);
    }

    public async Task<OperationResult> CreateAsync(ScheduleInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = ScheduleValidator.Validate(input);
        await CheckRelationsAndConflictsAsync(input, 0, result, ct);
        if (!result.Succeeded)
            return result;

        await _schedules.InsertAsync(input, ct);
        return result;
    }

    public async Task<OperationResult> UpdateAsync(int id, ScheduleInput input, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var result = ScheduleValidator.Validate(input);
        await CheckRelationsAndConflictsAsync(input, id, result, ct);
        if (!result.Succeeded)
            return result;

        var updated = await _schedules.UpdateAsync(id, input, ct);
        return updated ? result : OperationResult.Failure("The schedule no longer exists.");
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        _current.EnsureAdmin();

        var deleted = await _schedules.DeleteAsync(id, ct);
        return deleted ? OperationResult.Success() : OperationResult.Failure("The schedule no longer exists.");
    }

    private async Task CheckRelationsAndConflictsAsync(ScheduleInput input, int excludeId, OperationResult result, CancellationToken ct)
    {
        if (input.CourseId > 0 && await _courses.GetByIdAsync(input.CourseId, ct) == null)
        {
            result.AddField(nameof(ScheduleInput.CourseId), "The selected course does not exist.");
            return;
        }

        // Only look for conflicts when the basic data is valid.
        if (result.FieldErrors.ContainsKey(nameof(ScheduleInput.Day))
            || result.FieldErrors.ContainsKey(nameof(ScheduleInput.StartTime))
            || result.FieldErrors.ContainsKey(nameof(ScheduleInput.EndTime)))
            return;

        if (input.Room.Length > 0)
        {
            var roomConflict = await _schedules.FindRoomConflictAsync(input, excludeId, ct);
            if (roomConflict != null)
            {
                result.AddField(nameof(ScheduleInput.Room),
                    $"Room {input.Room} is already booked on {input.Day} from {Formats.Time(roomConflict.StartTime)} to {Formats.Time(roomConflict.EndTime)} ({roomConflict.CourseCode}).");
            }
        }

        if (input.InstructorName.Length > 0)
        {
            var instructorConflict = await _schedules.FindInstructorConflictAsync(input, excludeId, ct);
            if (instructorConflict != null)
            {
                result.AddField(nameof(ScheduleInput.InstructorName),
                    $"{input.InstructorName} already teaches {instructorConflict.CourseCode} on {input.Day} from {Formats.Time(instructorConflict.StartTime)} to {Formats.Time(instructorConflict.EndTime)}.");
            }
        }
    }

    private static IReadOnlyList<ScheduleDto> SortByWeek(List<ScheduleDto> list)
    {
        var order = AcademicRules.WeekDays.ToList();
        return list
            .OrderBy(s => order.IndexOf(s.Day))
            .ThenBy(s => s.StartTime)
            .ThenBy(s => s.CourseCode)
            .ToList();
    }
}
