namespace StudentManagementSystem.Infrastructure.Data;

/// <summary>Factory methods that create explicitly typed SqlParameter objects.</summary>
public static class Sql
{
    public static readonly SqlParameter[] None = Array.Empty<SqlParameter>();

    private static SqlParameter Create(string name, SqlDbType type, object? value, int size = 0)
    {
        var parameter = size != 0 ? new SqlParameter(name, type, size) : new SqlParameter(name, type);
        parameter.Value = value ?? DBNull.Value;
        return parameter;
    }

    public static SqlParameter Int(string name, int? value) => Create(name, SqlDbType.Int, value);
    public static SqlParameter NVar(string name, string? value, int size) => Create(name, SqlDbType.NVarChar, value, size);
    public static SqlParameter Date(string name, DateTime? value) => Create(name, SqlDbType.Date, value);
    public static SqlParameter DateTime2(string name, DateTime? value) => Create(name, SqlDbType.DateTime2, value);
    public static SqlParameter Time(string name, TimeSpan value) => Create(name, SqlDbType.Time, value);
    public static SqlParameter Bit(string name, bool value) => Create(name, SqlDbType.Bit, value);

    public static SqlParameter Dec(string name, decimal? value)
    {
        var parameter = Create(name, SqlDbType.Decimal, value);
        parameter.Precision = 5;
        parameter.Scale = 2;
        return parameter;
    }

    /// <summary>Escapes LIKE wildcards so that user text is matched literally.</summary>
    public static string Like(string text)
    {
        return text.Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
    }

    /// <summary>Returns null for empty text so that the "@Text IS NULL" filter is skipped.</summary>
    public static string? LikeOrNull(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : Like(text);
    }

    public static int? EnumInt<T>(T? value) where T : struct, Enum
    {
        return value.HasValue ? Convert.ToInt32(value.Value) : null;
    }
}

/// <summary>NULL-safe column readers for SqlDataReader (IsDBNull checks).</summary>
public static class Rd
{
    public static string Str(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? string.Empty : r.GetString(i);
    }

    public static string? StrN(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetString(i);
    }

    public static int Int(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? 0 : r.GetInt32(i);
    }

    public static int? IntN(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetInt32(i);
    }

    public static decimal? DecN(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? null : r.GetDecimal(i);
    }

    public static DateTime Date(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? DateTime.MinValue : r.GetDateTime(i);
    }

    public static bool Bool(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return !r.IsDBNull(i) && r.GetBoolean(i);
    }

    public static TimeSpan Time(this SqlDataReader r, string column)
    {
        var i = r.GetOrdinal(column);
        return r.IsDBNull(i) ? TimeSpan.Zero : r.GetTimeSpan(i);
    }
}
