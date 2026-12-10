using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Entities;

public class Course
{
    public int Id { get; set; }
    public string CourseCode { get; set; } = string.Empty;
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CreditHours { get; set; }
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public int AcademicYear { get; set; }
    public Semester Semester { get; set; }
    public string? InstructorName { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Schedule> Schedules { get; set; } = new List<Schedule>();
}
