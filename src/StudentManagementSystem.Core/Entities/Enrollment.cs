using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Entities;

public class Enrollment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int CourseId { get; set; }
    public Course Course { get; set; } = null!;
    public DateTime EnrollmentDate { get; set; } = DateTime.Now;
    public decimal? Grade { get; set; }
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Enrolled;
}
