namespace StudentManagementSystem.Core.Interfaces;

/// <summary>
/// Explicit ADO.NET transaction control. All repository calls made between
/// <see cref="BeginTransactionAsync"/> and Commit/Rollback share the same SqlConnection and SqlTransaction.
/// </summary>
public interface IUnitOfWork
{
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);

    /// <summary>True for SQL Server errors 2601 / 2627 (duplicate key or unique constraint).</summary>
    bool IsUniqueConstraintViolation(Exception ex);

    /// <summary>True for SQL Server error 547 (foreign key / check constraint conflict).</summary>
    bool IsForeignKeyViolation(Exception ex);
}
