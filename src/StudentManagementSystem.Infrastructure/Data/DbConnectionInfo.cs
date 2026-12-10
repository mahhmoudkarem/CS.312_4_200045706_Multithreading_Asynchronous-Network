namespace StudentManagementSystem.Infrastructure.Data;

public sealed class DbConnectionInfo
{
    public DbConnectionInfo(string connectionString)
    {
        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }
}
