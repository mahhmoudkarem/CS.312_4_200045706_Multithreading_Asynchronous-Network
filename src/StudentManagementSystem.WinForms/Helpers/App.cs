using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;

namespace StudentManagementSystem.WinForms.Helpers;

/// <summary>Composition root helpers: service access, session flags and error handling.</summary>
public static class App
{
    public static IServiceProvider Provider { get; set; } = null!;

    public static bool LogoutRequested { get; set; }

    public static ICurrentUserService CurrentUser => Provider.GetRequiredService<ICurrentUserService>();

    public static AcademicSettings Academic => Provider.GetRequiredService<AcademicSettings>();

    /// <summary>Runs a service call inside its own DI scope (one DbContext per operation).</summary>
    public static async Task<T> CallAsync<TService, T>(Func<TService, Task<T>> action) where TService : notnull
    {
        using var scope = Provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<TService>();
        return await action(service);
    }

    public static async Task CallAsync<TService>(Func<TService, Task> action) where TService : notnull
    {
        using var scope = Provider.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<TService>();
        await action(service);
    }

    public static void LogException(Exception ex, string context)
    {
        var logger = Provider?.GetService<ILoggerFactory>()?.CreateLogger("StudentManagementSystem");
        logger?.LogError(ex, "{Context}", context);
    }

    public static string FriendlyMessage(Exception ex)
    {
        return ex switch
        {
            UnauthorizedAccessException => ex.Message,
            SqlException sql => SqlErrorTranslator.Translate(sql),
            _ => "An unexpected error occurred. The technical details were written to the log file."
        };
    }

    public static void HandleException(Exception ex, IWin32Window? owner = null)
    {
        LogException(ex, "Unhandled error");
        var message = FriendlyMessage(ex);
        if (owner != null)
            MessageBox.Show(owner, message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        else
            MessageBox.Show(message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
