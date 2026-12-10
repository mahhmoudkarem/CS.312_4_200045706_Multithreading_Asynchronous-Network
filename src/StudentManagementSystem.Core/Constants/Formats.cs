namespace StudentManagementSystem.Core.Constants;

public static class Formats
{
    public static string Time(TimeSpan t) => t.ToString(@"hh\:mm");
    public static string Date(DateTime d) => d.ToString("yyyy-MM-dd");
    public static string Grade(decimal? g) => g.HasValue ? g.Value.ToString("0.##") : "-";
}
