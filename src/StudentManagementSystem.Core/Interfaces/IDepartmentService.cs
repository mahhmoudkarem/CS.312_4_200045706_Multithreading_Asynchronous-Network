using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IDepartmentService
{
    // Public lookups (needed by the registration form)
    Task<IReadOnlyList<LookupItem>> GetFacultiesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<LookupItem>> GetDepartmentLookupAsync(int? facultyId, CancellationToken ct = default);

    // Admin operations
    Task<IReadOnlyList<DepartmentDto>> SearchAsync(string? text, int? facultyId, CancellationToken ct = default);
    Task<DepartmentInput?> GetForEditAsync(int id, CancellationToken ct = default);
    Task<OperationResult> CreateAsync(DepartmentInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, DepartmentInput input, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<StudentListDto>> GetStudentsAsync(int departmentId, CancellationToken ct = default);
}
