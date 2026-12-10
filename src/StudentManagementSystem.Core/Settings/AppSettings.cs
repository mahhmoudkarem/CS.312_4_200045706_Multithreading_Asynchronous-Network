using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Settings;

public class AcademicSettings
{
    public int MinimumRegistrationAge { get; set; } = 16;
    public Semester CurrentSemester { get; set; } = Semester.First;
}
