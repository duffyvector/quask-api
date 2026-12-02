using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace vectorapp.Configuration;

/// <summary>
/// Handles execution of queries against external/dynamic database connections.
/// This allows executing queries against databases other than the main vectorapp database.
/// Manages connection pooling via ADO.NET connection pooling (SQL Server).
/// Connection pooling is automatic - the connection string itself manages pool lifecycle.
/// </summary>
public class DynamicConnectionExecutor
{
    /// <summary>
    /// Execes a query against a specific connection string and returns results as DataTable.
    /// Automatically handles connection pooling based on the connection string.
    /// Connection pooling improves performance on repeated queries to the same database.
    /// </summary>
    /// <param name="connectionString">The SQL Server connection string (may be encrypted)</param>
    /// <param name="query">The SQL query to execute</param>
    /// <param name="commandType">Text (default) or StoredProcedure</param>
    /// <returns>DataTable with query results</returns>
    public async Task<DataTable> ExecuteQueryAsync(
        string connectionString,
        string query,
        CommandType commandType = CommandType.Text)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString), "Connection string is required");

        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentNullException(nameof(query), "Query is required");

        var dataTable = new DataTable();

        try
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = query;
                    command.CommandType = commandType;
                    command.CommandTimeout = 300; // 5 minutes timeout

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        dataTable.Load(reader);
                    }
                }
            }
        }
        catch (DbException ex)
        {
            throw new InvalidOperationException(
                $"Failed to execute query on SQL Server database. Message: {ex.Message}", ex);
        }

        return dataTable;
    }

    /// <summary>
    /// Executes a query and returns results as a list of dictionaries (key-value pairs).
    /// Useful for JSON serialization or object mapping.
    /// </summary>
    public async Task<List<Dictionary<string, object>>> ExecuteQueryAsDictionariesAsync(
        string connectionString,
        string query,
        CommandType commandType = CommandType.Text)
    {
        var dataTable = await ExecuteQueryAsync(connectionString, query, commandType);
        var result = new List<Dictionary<string, object>>();

        foreach (DataRow row in dataTable.Rows)
        {
            var rowDict = new Dictionary<string, object>();
            foreach (DataColumn column in dataTable.Columns)
            {
                rowDict[column.ColumnName] = row[column];
            }
            result.Add(rowDict);
        }

        return result;
    }

    /// <summary>
    /// Executes a non-query command (INSERT, UPDATE, DELETE) and returns rows affected.
    /// </summary>
    public async Task<int> ExecuteNonQueryAsync(
        string connectionString,
        string command,
        CommandType commandType = CommandType.Text)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));

        if (string.IsNullOrWhiteSpace(command))
            throw new ArgumentNullException(nameof(command));

        try
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = command;
                    cmd.CommandType = commandType;
                    cmd.CommandTimeout = 300;

                    return await cmd.ExecuteNonQueryAsync();
                }
            }
        }
        catch (DbException ex)
        {
            throw new InvalidOperationException(
                $"Failed to execute command on SQL Server database. Message: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Executes a scalar query (returns single value).
    /// Example: SELECT COUNT(*) FROM table
    /// </summary>
    public async Task<object> ExecuteScalarAsync(
        string connectionString,
        string query,
        CommandType commandType = CommandType.Text)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentNullException(nameof(connectionString));

        if (string.IsNullOrWhiteSpace(query))
            throw new ArgumentNullException(nameof(query));

        try
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();

                using (var command = connection.CreateCommand())
                {
                    command.CommandText = query;
                    command.CommandType = commandType;
                    command.CommandTimeout = 300;

                    return await command.ExecuteScalarAsync();
                }
            }
        }
        catch (DbException ex)
        {
            throw new InvalidOperationException(
                $"Failed to execute scalar query on SQL Server database. Message: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Tests if a connection is valid and accessible.
    /// Useful for validating connection configuration before using it.
    /// </summary>
    public async Task<bool> TestConnectionAsync(string connectionString)
    {
        try
        {
            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                return true;
            }
        }
        catch
        {
            return false;
        }
    }
}

