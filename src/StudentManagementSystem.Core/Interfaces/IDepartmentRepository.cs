using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IDepartmentRepository
{
    Task<List<LookupItem>> GetFacultiesAsync(CancellationToken ct = default);
    Task<List<LookupItem>> GetDepartmentLookupAsync(int? facultyId, CancellationToken ct = default);
    Task<List<DepartmentDto>> SearchAsync(string? text, int? facultyId, CancellationToken ct = default);
    Task<DepartmentInput?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> FacultyExistsAsync(int facultyId, CancellationToken ct = default);
    Task<bool> NameExistsAsync(int facultyId, string name, int? excludeId, CancellationToken ct = default);
    Task<bool> CodeExistsAsync(int facultyId, string code, int? excludeId, CancellationToken ct = default);
    Task<int> InsertAsync(DepartmentInput input, CancellationToken ct = default);
    Task UpdateAsync(int id, DepartmentInput input, CancellationToken ct = default);
    Task DeleteAsync(int id, CancellationToken ct = default);
    Task<int> CountStudentsAsync(int departmentId, CancellationToken ct = default);
    Task<int> CountCoursesAsync(int departmentId, CancellationToken ct = default);
}
