using Microsoft.Data.SqlClient;

namespace StudentManagementSystem.WinForms.Helpers;

/// <summary>Converts SQL Server error numbers into messages a user can understand.</summary>
public static class SqlErrorTranslator
{
    public static string Translate(SqlException ex)
    {
        switch (ex.Number)
        {
            case 2601:
            case 2627:
                return "A record with the same unique value already exists (duplicate National ID, Student ID, course code, ...).";
            case 547:
                return "The operation conflicts with related data (foreign key or check constraint). Remove or fix the related records first.";
            case 515:
                return "A required value is missing.";
            case 2628:
            case 8152:
                return "One of the values is too long for its database column.";
            case 1205:
                return "The database was busy (deadlock). Please try again.";
            case -2:
                return "The database did not respond in time (timeout). Please try again.";
            case 4060:
                return "The database could not be opened. Check the 'Database' name in appsettings.json.";
            case 18456:
                return "SQL Server rejected the login. Check the credentials / Windows authentication in appsettings.json.";
            case -1:
            case 2:
            case 53:
            case 233:
            case 10060:
                return "SQL Server is not reachable. Please check that SQL Server (or LocalDB) is running and try again.";
            default:
                return "A database error occurred (SQL error " + ex.Number + "). The details were written to the log file.";
        }
    }
}
