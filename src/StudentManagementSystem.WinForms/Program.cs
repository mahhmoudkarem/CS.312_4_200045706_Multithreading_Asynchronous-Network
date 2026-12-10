using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;
using StudentManagementSystem.Infrastructure;
using StudentManagementSystem.Services;
using StudentManagementSystem.WinForms.Forms;

namespace StudentManagementSystem.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
            .WriteTo.File(
                Path.Combine(AppContext.BaseDirectory, "logs", "app-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 14)
            .CreateLogger();

        Application.ThreadException += (_, e) => App.HandleException(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            Log.Fatal(e.ExceptionObject as Exception, "Fatal unhandled exception");

        try
        {
            using var host = BuildHost();
            App.Provider = host.Services;

            if (!InitializeDatabase(host.Services))
                return;

            RunApplication();
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "The application failed to start");
            MessageBox.Show(
                "The application could not start. Please check appsettings.json and the log file in the 'logs' folder.",
                "Student Management System", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    private static IHost BuildHost()
    {
        return Host.CreateDefaultBuilder()
            .UseContentRoot(AppContext.BaseDirectory)
            .UseSerilog(Log.Logger)
            .ConfigureServices((context, services) =>
            {
                var configuration = context.Configuration;
                var connectionString = configuration.GetConnectionString("DefaultConnection")
                                       ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing from appsettings.json.");

                services.AddSingleton(configuration.GetSection("Academic").Get<AcademicSettings>() ?? new AcademicSettings());

                services.AddInfrastructure(connectionString);
                services.AddApplicationServices();
            })
            .Build();
    }

    private static bool InitializeDatabase(IServiceProvider provider)
    {
        while (true)
        {
            OperationResult result;
            using (var scope = provider.CreateScope())
            {
                var initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();
                result = Task.Run(() => initializer.InitializeAsync()).GetAwaiter().GetResult();
            }

            if (result.Succeeded)
                return true;

            var answer = MessageBox.Show(
                result.AllMessages + "\n\nDo you want to try again?",
                "Database error", MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
            if (answer != DialogResult.Retry)
                return false;
        }
    }

    private static void RunApplication()
    {
        while (true)
        {
            App.LogoutRequested = false;

            using (var login = new LoginForm())
            {
                if (login.ShowDialog() != DialogResult.OK)
                    return;
            }

            var user = App.CurrentUser.User!;
            Form main = user.Role == AppRoles.Admin ? new AdminDashboardForm() : new StudentDashboardForm();
            Application.Run(main);
            main.Dispose();

            App.CurrentUser.SignOut();
            if (!App.LogoutRequested)
                return;
        }
    }
}
