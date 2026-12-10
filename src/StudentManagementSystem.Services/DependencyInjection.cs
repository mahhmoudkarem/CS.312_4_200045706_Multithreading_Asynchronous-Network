using Microsoft.Extensions.DependencyInjection;
using StudentManagementSystem.Services.Authentication;
using StudentManagementSystem.Services.CourseServices;
using StudentManagementSystem.Services.DashboardServices;
using StudentManagementSystem.Services.DepartmentServices;
using StudentManagementSystem.Services.EnrollmentServices;
using StudentManagementSystem.Services.ReportServices;
using StudentManagementSystem.Services.ScheduleServices;
using StudentManagementSystem.Services.StudentServices;

namespace StudentManagementSystem.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Stateless / session-wide singletons
        services.AddSingleton<ICurrentUserService, CurrentUserService>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<IReportExporter, ReportExporter>();

        // Business services: one scope (and one database session) per operation
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<IScheduleService, ScheduleService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
