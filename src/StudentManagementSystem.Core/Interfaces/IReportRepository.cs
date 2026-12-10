using System.Data;
using StudentManagementSystem.Core.DTOs;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Interfaces;

public interface IReportRepository
{
    /// <summary>Runs the SQL of the requested report and returns the result as a DataTable (SqlDataAdapter.Fill).</summary>
    Task<DataTable> GetReportTableAsync(ReportType type, ReportFilter filter, int? studentId, CancellationToken ct = default);
}
