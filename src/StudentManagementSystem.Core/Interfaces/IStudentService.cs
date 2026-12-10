using System.Data;
using StudentManagementSystem.Core.DTOs;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Interfaces;

public interface IStudentService
{
    // Admin operations
    Task<IReadOnlyList<StudentListDto>> SearchAsync(StudentSearchFilter filter, CancellationToken ct = default);
    Task<DataTable> SearchTableAsync(StudentSearchFilter filter, CancellationToken ct = default);
    Task<StudentDetailsDto?> GetDetailsAsync(int id, CancellationToken ct = default);
    Task<StudentInput?> GetForEditAsync(int id, CancellationToken ct = default);
    Task<StudentListDto?> FindByStudentCodeAsync(string studentCode, CancellationToken ct = default);
    Task<OperationResult<string>> CreateAsync(StudentInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, StudentInput input, CancellationToken ct = default);
    Task<OperationResult> ChangeStatusAsync(int id, StudentStatus status, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default);

    // Public: self registration (no admin approval)
    Task<OperationResult<string>> RegisterAsync(StudentInput input, CancellationToken ct = default);

    // Student self-service
    Task<StudentDetailsDto?> GetMyProfileAsync(CancellationToken ct = default);
    Task<OperationResult> UpdateMyContactAsync(ContactUpdateInput input, CancellationToken ct = default);
}
