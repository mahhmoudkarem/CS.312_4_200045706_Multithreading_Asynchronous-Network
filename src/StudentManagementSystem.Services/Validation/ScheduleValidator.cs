namespace StudentManagementSystem.Services.Validation;

public static class ScheduleValidator
{
    public static OperationResult Validate(ScheduleInput input)
    {
        input.Room = (input.Room ?? string.Empty).Trim();
        input.InstructorName = (input.InstructorName ?? string.Empty).Trim();

        var result = new OperationResult();

        if (input.CourseId <= 0)
            result.AddField(nameof(ScheduleInput.CourseId), "Course is required.");

        if (!Enum.IsDefined(typeof(DayOfWeek), input.Day))
            result.AddField(nameof(ScheduleInput.Day), "Day must be selected.");

        var dayLength = TimeSpan.FromHours(24);
        if (input.StartTime < TimeSpan.Zero || input.StartTime >= dayLength)
            result.AddField(nameof(ScheduleInput.StartTime), "Start time is required.");
        if (input.EndTime <= TimeSpan.Zero || input.EndTime >= dayLength)
            result.AddField(nameof(ScheduleInput.EndTime), "End time is required.");
        if (result.FieldErrors.ContainsKey(nameof(ScheduleInput.StartTime)) == false
            && result.FieldErrors.ContainsKey(nameof(ScheduleInput.EndTime)) == false
            && input.EndTime <= input.StartTime)
            result.AddField(nameof(ScheduleInput.EndTime), "End time must be later than start time.");

        if (input.Room.Length == 0)
            result.AddField(nameof(ScheduleInput.Room), "Room is required.");
        else if (input.Room.Length > 30)
            result.AddField(nameof(ScheduleInput.Room), "Room must not exceed 30 characters.");

        if (input.InstructorName.Length == 0)
            result.AddField(nameof(ScheduleInput.InstructorName), "Instructor name is required.");
        else if (input.InstructorName.Length > 100)
            result.AddField(nameof(ScheduleInput.InstructorName), "Instructor name must not exceed 100 characters.");

        return result;
    }
}
