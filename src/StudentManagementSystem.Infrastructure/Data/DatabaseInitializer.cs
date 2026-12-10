using System.Text.RegularExpressions;

namespace StudentManagementSystem.Infrastructure.Data;

/// <summary>
/// Makes sure the database exists. If it does not (or its tables are missing) the SQL scripts that are shipped
/// in the "Database" folder (01_CreateDatabase.sql, 02_CreateTables.sql, 03_SeedData.sql) are executed with ADO.NET.
/// </summary>
public sealed class DatabaseInitializer : IDatabaseInitializer
{
    private const string TemplateDatabaseName = "StudentManagementSystemDb";

    private readonly DbConnectionInfo _info;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(DbConnectionInfo info, ILogger<DatabaseInitializer> logger)
    {
        _info = info;
        _logger = logger;
    }

    public async Task<OperationResult> InitializeAsync(CancellationToken ct = default)
    {
        try
        {
            var target = new SqlConnectionStringBuilder(_info.ConnectionString);
            var databaseName = target.InitialCatalog;
            if (string.IsNullOrWhiteSpace(databaseName) || databaseName.Contains(']'))
                return OperationResult.Failure("The connection string must contain a valid 'Database' (Initial Catalog) value.");

            var master = new SqlConnectionStringBuilder(_info.ConnectionString) { InitialCatalog = "master" };

            var databaseExists = await DatabaseExistsAsync(master.ConnectionString, databaseName, ct);
            if (!databaseExists)
            {
                _logger.LogInformation("Database {Database} not found - running creation scripts.", databaseName);
                await RunScriptAsync("01_CreateDatabase.sql", master.ConnectionString, databaseName, ct);
            }

            var tablesExist = await TablesExistAsync(target.ConnectionString, ct);
            if (!tablesExist)
            {
                await RunScriptAsync("02_CreateTables.sql", target.ConnectionString, databaseName, ct);
                await RunScriptAsync("03_SeedData.sql", target.ConnectionString, databaseName, ct);
            }

            return OperationResult.Success();
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Database initialization failed (SQL error {Number}).", ex.Number);
            return OperationResult.Failure(
                "Could not connect to SQL Server (or run the database scripts).\n\n" +
                "Check that SQL Server / LocalDB is running and that the connection string in appsettings.json is correct.\n\n" +
                "SQL Server says: " + ex.Message);
        }
        catch (FileNotFoundException ex)
        {
            _logger.LogError(ex, "A database script is missing.");
            return OperationResult.Failure("A database script is missing: " + ex.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database initialization failed.");
            return OperationResult.Failure("The database could not be initialized. Details were written to the log file in the 'logs' folder.");
        }
    }

    private static async Task<bool> DatabaseExistsAsync(string masterConnectionString, string databaseName, CancellationToken ct)
    {
        await using var connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name = @Name", connection);
        command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 128) { Value = databaseName });
        var count = Convert.ToInt32(await command.ExecuteScalarAsync(ct));
        return count > 0;
    }

    private static async Task<bool> TablesExistAsync(string connectionString, CancellationToken ct)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("SELECT COUNT(*) FROM sys.tables WHERE name IN (N'Students', N'Users', N'Roles')", connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync(ct)) == 3;
    }

    private async Task RunScriptAsync(string fileName, string connectionString, string databaseName, CancellationToken ct)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Database", fileName);
        if (!File.Exists(path))
            throw new FileNotFoundException("Database script not found.", path);

        var script = (await File.ReadAllTextAsync(path, ct)).Replace(TemplateDatabaseName, databaseName);

        // SSMS "GO" is not T-SQL: split the script into batches and run each batch with ExecuteNonQuery.
        var batches = Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);

        foreach (var batch in batches)
        {
            if (string.IsNullOrWhiteSpace(batch))
                continue;

            await using var command = new SqlCommand(batch, connection) { CommandTimeout = 120 };
            await command.ExecuteNonQueryAsync(ct);
        }

        _logger.LogInformation("Script {Script} executed.", fileName);
    }
}
