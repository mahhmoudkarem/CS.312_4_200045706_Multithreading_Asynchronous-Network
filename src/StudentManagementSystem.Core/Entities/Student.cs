using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Entities;

public class Student
{
    public int Id { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; } = null!;
    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public int AcademicYear { get; set; }
    public DateTime EnrollmentDate { get; set; } = DateTime.Now;
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}
