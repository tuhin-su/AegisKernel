using AegisKernel.Core;
using Npgsql;

namespace AegisKernel.Adapters.Database;

public class PgsqlAdapter : BaseAdapter
{
    private NpgsqlConnection? _connection;

    public override async Task Initialize()
    {
        var connectionString = Config<string>("Database:ConnectionString");
        
        if (!string.IsNullOrEmpty(connectionString))
        {
            _connection = new NpgsqlConnection(connectionString);
            try
            {
                await _connection.OpenAsync();
                Console.WriteLine("PostgreSQL connection established");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to connect to PostgreSQL: {ex.Message}");
            }
        }
    }

    public override async Task Dispose()
    {
        if (_connection != null)
        {
            await _connection.CloseAsync();
            await _connection.DisposeAsync();
        }
    }

    public async Task<T?> QuerySingle<T>(string sql, object? parameters = null)
    {
        if (_connection == null || _connection.State != System.Data.ConnectionState.Open)
        {
            throw new InvalidOperationException("Database connection is not available");
        }

        await using var cmd = new NpgsqlCommand(sql, _connection);
        
        // Add parameters if provided
        if (parameters != null)
        {
            foreach (var prop in parameters.GetType().GetProperties())
            {
                cmd.Parameters.AddWithValue(prop.Name, prop.GetValue(parameters) ?? DBNull.Value);
            }
        }

        await using var reader = await cmd.ExecuteReaderAsync();
        
        if (await reader.ReadAsync())
        {
            // Simple implementation - can be enhanced for complex types
            return (T?)reader.GetValue(0);
        }

        return default;
    }

    public async Task<int> Execute(string sql, object? parameters = null)
    {
        if (_connection == null || _connection.State != System.Data.ConnectionState.Open)
        {
            throw new InvalidOperationException("Database connection is not available");
        }

        await using var cmd = new NpgsqlCommand(sql, _connection);
        
        if (parameters != null)
        {
            foreach (var prop in parameters.GetType().GetProperties())
            {
                cmd.Parameters.AddWithValue(prop.Name, prop.GetValue(parameters) ?? DBNull.Value);
            }
        }

        return await cmd.ExecuteNonQueryAsync();
    }
}
