using System.ComponentModel;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.DTOs;

public class StudentInput
{
    public string FullName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-18);
    public Gender Gender { get; set; } = Gender.Male;
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public int FacultyId { get; set; }
    public int DepartmentId { get; set; }
    public int AcademicYear { get; set; } = 1;
    public StudentStatus Status { get; set; } = StudentStatus.Active;
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
}

public class ContactUpdateInput
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}

public class StudentSearchFilter
{
    /// <summary>Matches part of the full name or part of the Student ID.</summary>
    public string? Text { get; set; }
    public int? DepartmentId { get; set; }
    public int? AcademicYear { get; set; }
    public StudentStatus? Status { get; set; }
}

public class StudentListDto
{
    [Browsable(false)]
    public int Id { get; set; }

    [DisplayName("Student ID")]
    public string StudentId { get; set; } = string.Empty;

    [DisplayName("Full Name")]
    public string FullName { get; set; } = string.Empty;

    public string Department { get; set; } = string.Empty;

    [DisplayName("Year")]
    public int AcademicYear { get; set; }

    public StudentStatus Status { get; set; }

    public string Phone { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    [DisplayName("Registered")]
    public DateTime RegisteredOn { get; set; }
}

public class StudentDetailsDto
{
    public int Id { get; set; }
    public string StudentId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string MaskedNationalId { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Faculty { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int AcademicYear { get; set; }
    public DateTime EnrollmentDate { get; set; }
    public StudentStatus Status { get; set; }
    public int ActiveEnrollments { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
