using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using StudentManagementSystem.Infrastructure;
using StudentManagementSystem.Services;
using StudentManagementSystem.Services.Authentication;

namespace StudentManagementSystem.ServerApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show("An unexpected error occurred: " + e.Exception.Message, "Administration Server",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        try
        {
            using var host = Host.CreateDefaultBuilder()
                .UseContentRoot(AppContext.BaseDirectory)
                .ConfigureServices((context, services) =>
                {
                    var connectionString = context.Configuration.GetConnectionString("DefaultConnection")
                                           ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing from appsettings.json.");

                    services.AddSingleton(context.Configuration.GetSection("Academic").Get<AcademicSettings>() ?? new AcademicSettings());
                    services.AddInfrastructure(connectionString);
                    services.AddApplicationServices();

                    // Many clients are served at the same time, so every request needs its own identity:
                    // on the server ICurrentUserService is scoped (one instance per request) instead of a singleton.
                    services.AddScoped<ICurrentUserService, CurrentUserService>();
                })
                .Build();

            if (!InitializeDatabase(host.Services))
                return;

            Application.Run(new ServerForm(host.Services));
        }
        catch (Exception ex)
        {
            MessageBox.Show("The server could not start: " + ex.Message, "Administration Server",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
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

            var answer = MessageBox.Show(result.AllMessages + "\n\nDo you want to try again?", "Database error",
                MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
            if (answer != DialogResult.Retry)
                return false;
        }
    }
}
