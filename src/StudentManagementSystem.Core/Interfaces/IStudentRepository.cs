using System.Data;
using StudentManagementSystem.Core.DTOs;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Interfaces;

public interface IStudentRepository
{
    /// <summary>Connected read (SqlDataReader).</summary>
    Task<List<StudentListDto>> SearchAsync(StudentSearchFilter filter, CancellationToken ct = default);

    /// <summary>Disconnected read (SqlDataAdapter.Fill into a DataTable) for grid binding.</summary>
    Task<DataTable> SearchTableAsync(StudentSearchFilter filter, CancellationToken ct = default);

    Task<List<StudentListDto>> GetByDepartmentAsync(int departmentId, CancellationToken ct = default);
    Task<StudentListDto?> FindByCodeAsync(string studentCode, CancellationToken ct = default);
    Task<StudentRecord?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<int> CountEnrollmentsAsync(int studentId, CancellationToken ct = default);
    Task<int> CountActiveEnrollmentsAsync(int studentId, CancellationToken ct = default);
    Task<bool> NationalIdExistsAsync(string nationalId, int? excludeId, CancellationToken ct = default);
    Task<string?> GetLastStudentCodeAsync(string prefix, CancellationToken ct = default);
    Task<int> InsertAsync(StudentRecord student, CancellationToken ct = default);
    Task UpdateAsync(StudentRecord student, CancellationToken ct = default);
    Task UpdateStatusAsync(int id, StudentStatus status, CancellationToken ct = default);
    Task UpdateContactAsync(int id, ContactUpdateInput contact, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);

    /// <summary>DataSet with Tables[0] = student header row and Tables[1] = the student's enrollments.</summary>
    Task<DataSet> GetAcademicDataSetAsync(int studentId, CancellationToken ct = default);
}
