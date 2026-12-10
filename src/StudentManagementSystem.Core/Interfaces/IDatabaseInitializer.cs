using StudentManagementSystem.Core.DTOs;

namespace StudentManagementSystem.Core.Interfaces;

public interface IDatabaseInitializer
{
    Task<OperationResult> InitializeAsync(CancellationToken ct = default);
}
