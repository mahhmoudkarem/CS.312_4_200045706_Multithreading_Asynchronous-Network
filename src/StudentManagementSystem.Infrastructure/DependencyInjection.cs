using Microsoft.Extensions.DependencyInjection;
using StudentManagementSystem.Infrastructure.Data;
using StudentManagementSystem.Infrastructure.Repositories;

namespace StudentManagementSystem.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddSingleton(new DbConnectionInfo(connectionString));

        // One SqlDb per scope = one connection / transaction context per UI operation.
        services.AddScoped<SqlDb>();
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<SqlDb>());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<ICourseRepository, CourseRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        services.AddScoped<IDashboardRepository, DashboardRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();

        services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();

        return services;
    }
}
