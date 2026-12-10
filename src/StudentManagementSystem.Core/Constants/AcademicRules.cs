namespace StudentManagementSystem.Core.Constants;

public static class AcademicRules
{
    public const int MinAcademicYear = 1;
    public const int MaxAcademicYear = 4;
    public const int MinCreditHours = 1;
    public const int MaxCreditHours = 6;
    public const decimal PassMark = 50m;

    public static readonly DayOfWeek[] WeekDays =
    {
        DayOfWeek.Saturday, DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday,
        DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
    };
}
