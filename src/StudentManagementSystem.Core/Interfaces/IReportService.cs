using StudentManagementSystem.Core.DTOs;
using StudentManagementSystem.Core.Enums;

namespace StudentManagementSystem.Core.Interfaces;

public interface IReportService
{
    Task<OperationResult<ReportTable>> GenerateAsync(ReportType type, ReportFilter filter, CancellationToken ct = default);
}

public interface IReportExporter
{
    byte[] ToPdf(ReportTable table);
    byte[] ToExcel(ReportTable table);
}
