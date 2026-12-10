namespace StudentManagementSystem.Infrastructure.Data;

/// <summary>
/// Thin ADO.NET layer used by every repository.
/// - Outside a transaction each call opens its own SqlConnection inside a "using" block and disposes it.
/// - Inside a transaction (BeginTransactionAsync ... CommitAsync/RollbackAsync) every call reuses the
///   same SqlConnection and SqlTransaction.
/// One instance lives per DI scope (one scope per UI operation).
/// </summary>
public sealed class SqlDb : IUnitOfWork, IDisposable
{
    private readonly string _connectionString;
    private SqlConnection? _transactionConnection;
    private SqlTransaction? _transaction;

    public SqlDb(DbConnectionInfo info)
    {
        _connectionString = info.ConnectionString;
    }

    // ------------------------------------------------------------ plumbing

    private async Task<T> RunAsync<T>(Func<SqlConnection, SqlTransaction?, Task<T>> work, CancellationToken ct)
    {
        if (_transaction != null && _transactionConnection != null)
            return await work(_transactionConnection, _transaction);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(ct);
        return await work(connection, null);
    }

    private static SqlCommand CreateCommand(SqlConnection connection, SqlTransaction? transaction, string sql, SqlParameter[] parameters)
    {
        var command = new SqlCommand(sql, connection, transaction)
        {
            CommandType = CommandType.Text,
            CommandTimeout = 30
        };
        if (parameters.Length > 0)
            command.Parameters.AddRange(parameters);
        return command;
    }

    // ------------------------------------------------------------ commands

    /// <summary>INSERT / UPDATE / DELETE. Returns the number of affected rows.</summary>
    public Task<int> ExecuteNonQueryAsync(string sql, SqlParameter[] parameters, CancellationToken ct = default)
    {
        return RunAsync(async (connection, transaction) =>
        {
            await using var command = CreateCommand(connection, transaction, sql, parameters);
            return await command.ExecuteNonQueryAsync(ct);
        }, ct);
    }

    /// <summary>Returns the first column of the first row, or null (SQL NULL / no rows).</summary>
    public Task<object?> ExecuteScalarAsync(string sql, SqlParameter[] parameters, CancellationToken ct = default)
    {
        return RunAsync<object?>(async (connection, transaction) =>
        {
            await using var command = CreateCommand(connection, transaction, sql, parameters);
            var value = await command.ExecuteScalarAsync(ct);
            return value is DBNull ? null : value;
        }, ct);
    }

    public async Task<int> ExecuteCountAsync(string sql, SqlParameter[] parameters, CancellationToken ct = default)
    {
        var value = await ExecuteScalarAsync(sql, parameters, ct);
        return value == null ? 0 : Convert.ToInt32(value);
    }

    /// <summary>INSERT ... ; SELECT CAST(SCOPE_IDENTITY() AS INT) - returns the new primary key.</summary>
    public async Task<int> ExecuteInsertAsync(string insertSql, SqlParameter[] parameters, CancellationToken ct = default)
    {
        var value = await ExecuteScalarAsync(insertSql + "; SELECT CAST(SCOPE_IDENTITY() AS INT);", parameters, ct);
        return value == null ? 0 : Convert.ToInt32(value);
    }

    /// <summary>SELECT read with a SqlDataReader (ExecuteReader) and a row mapper.</summary>
    public Task<List<T>> QueryAsync<T>(string sql, SqlParameter[] parameters, Func<SqlDataReader, T> map, CancellationToken ct = default)
    {
        return RunAsync(async (connection, transaction) =>
        {
            await using var command = CreateCommand(connection, transaction, sql, parameters);
            await using var reader = await command.ExecuteReaderAsync(ct);
            var list = new List<T>();
            while (await reader.ReadAsync(ct))
                list.Add(map(reader));
            return list;
        }, ct);
    }

    public async Task<T?> QuerySingleAsync<T>(string sql, SqlParameter[] parameters, Func<SqlDataReader, T> map, CancellationToken ct = default) where T : class
    {
        var list = await QueryAsync(sql, parameters, map, ct);
        return list.FirstOrDefault();
    }

    /// <summary>Disconnected read: SqlDataAdapter.Fill into a DataTable.</summary>
    public Task<DataTable> FillTableAsync(string sql, SqlParameter[] parameters, CancellationToken ct = default)
    {
        return RunAsync(async (connection, transaction) =>
        {
            await using var command = CreateCommand(connection, transaction, sql, parameters);
            using var adapter = new SqlDataAdapter(command);
            var table = new DataTable();
            await Task.Run(() => adapter.Fill(table), ct);
            return table;
        }, ct);
    }

    /// <summary>Disconnected read of several result sets (SELECT; SELECT;) into one DataSet.</summary>
    public Task<DataSet> FillDataSetAsync(string sql, SqlParameter[] parameters, CancellationToken ct = default)
    {
        return RunAsync(async (connection, transaction) =>
        {
            await using var command = CreateCommand(connection, transaction, sql, parameters);
            using var adapter = new SqlDataAdapter(command);
            var dataSet = new DataSet();
            await Task.Run(() => adapter.Fill(dataSet), ct);
            return dataSet;
        }, ct);
    }

    // ------------------------------------------------------------ transactions

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_transaction != null)
            throw new InvalidOperationException("A transaction is already active.");

        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(ct);
            _transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
            _transactionConnection = connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction == null)
            throw new InvalidOperationException("There is no active transaction to commit.");

        try
        {
            await _transaction.CommitAsync(ct);
        }
        finally
        {
            await EndTransactionAsync();
        }
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction == null)
            return;

        try
        {
            await _transaction.RollbackAsync(ct);
        }
        finally
        {
            await EndTransactionAsync();
        }
    }

    private async Task EndTransactionAsync()
    {
        if (_transaction != null)
            await _transaction.DisposeAsync();
        if (_transactionConnection != null)
            await _transactionConnection.DisposeAsync();
        _transaction = null;
        _transactionConnection = null;
    }

    // ------------------------------------------------------------ error classification

    public bool IsUniqueConstraintViolation(Exception ex) =>
        ex is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);

    public bool IsForeignKeyViolation(Exception ex) =>
        ex is SqlException sql && sql.Number == 547;

    public void Dispose()
    {
        // Disposing an uncommitted transaction rolls it back.
        _transaction?.Dispose();
        _transactionConnection?.Dispose();
        _transaction = null;
        _transactionConnection = null;
    }
}
