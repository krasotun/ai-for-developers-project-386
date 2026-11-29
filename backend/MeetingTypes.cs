using System.Text.Json;
using Npgsql;

internal sealed record MeetingType(string Id, string Name, string Description, int DurationMinutes);

internal static class MeetingTypes
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    internal static async Task MigrateAsync(NpgsqlDataSource database)
    {
        var assembly = typeof(MeetingTypes).Assembly;
        foreach (string migration in assembly.GetManifestResourceNames().Where(name => name.StartsWith("Backend.Migrations.", StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(migration)!;
            using var reader = new StreamReader(stream);
            await using var command = database.CreateCommand(await reader.ReadToEndAsync());
            await command.ExecuteNonQueryAsync();
        }
    }

    internal static async Task<IResult> CreateAsync(HttpRequest request, NpgsqlDataSource database, CancellationToken cancellationToken)
    {
        MeetingType? data;
        try
        {
            data = await JsonSerializer.DeserializeAsync<MeetingType>(request.Body, Json, cancellationToken);
        }
        catch (JsonException)
        {
            return InvalidData();
        }

        if (data is null || !ValidText(data.Id) || !ValidText(data.Name) || !ValidText(data.Description) || data.DurationMinutes <= 0)
        {
            return InvalidData();
        }

        await using var command = database.CreateCommand("""
            INSERT INTO meeting_types (id, name, description, duration_minutes)
            VALUES ($1, $2, $3, $4) ON CONFLICT (id) DO NOTHING
            """);
        command.Parameters.AddWithValue(data.Id);
        command.Parameters.AddWithValue(data.Name);
        command.Parameters.AddWithValue(data.Description);
        command.Parameters.AddWithValue(data.DurationMinutes);
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            return Results.Conflict(new { code = "meeting_type_exists", message = "Этот идентификатор типа встречи уже занят." });
        }

        return Results.Created((string?)null, data);
    }

    internal static async Task<IResult> ListAsync(NpgsqlDataSource database, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("SELECT id, name, description, duration_minutes FROM meeting_types ORDER BY id");
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        List<MeetingType> types = [];
        while (await reader.ReadAsync(cancellationToken))
        {
            types.Add(new(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetInt32(3)));
        }
        return Results.Ok(types);
    }

    private static bool ValidText(string? value) => !string.IsNullOrWhiteSpace(value) && !value.Contains('\0');

    private static IResult InvalidData() => Results.BadRequest(new
    {
        code = "invalid_data",
        message = "Заполните идентификатор, название и описание. Длительность должна быть целым положительным числом минут."
    });
}
