using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Backend.Tests;

public sealed class CalendarDatabase : IAsyncLifetime
{
    private readonly string name = $"calendar_test_{Guid.NewGuid():N}";
    private readonly string admin = Environment.GetEnvironmentVariable("CALENDAR_TEST_POSTGRES")
        ?? "Host=localhost;Database=postgres;Username=postgres";

    public WebApplicationFactory<Program> StartServer() => new WebApplicationFactory<Program>()
        .WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Calendar",
            new NpgsqlConnectionStringBuilder(admin) { Database = name, Pooling = false }.ConnectionString));

    public Task InitializeAsync() => ExecuteAsync($"CREATE DATABASE {name}");
    public Task DisposeAsync() => ExecuteAsync($"DROP DATABASE {name}");

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
