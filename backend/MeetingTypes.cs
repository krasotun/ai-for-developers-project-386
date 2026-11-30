using System.Text.Json;
using Npgsql;

namespace Backend;

internal sealed record MeetingType(string Id, string Name, string Description, int DurationMinutes);

internal static class MeetingTypes
{
    // Names are matched exactly as documented in the contract, so unknown casing is invalid data.
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = false,
    };

    internal static async Task<IResult> CreateAsync(HttpRequest request, NpgsqlDataSource database)
    {
        MeetingType? meetingType;
        try
        {
            meetingType = await JsonSerializer.DeserializeAsync<MeetingType>(
                request.Body, Json, request.HttpContext.RequestAborted);
        }
        catch (JsonException)
        {
            return InvalidData();
        }

        if (meetingType is null
            || !IsRequiredText(meetingType.Id)
            || !IsRequiredText(meetingType.Name)
            || !IsRequiredText(meetingType.Description)
            || meetingType.DurationMinutes <= 0)
        {
            return InvalidData();
        }

        await using var command = database.CreateCommand("""
            INSERT INTO meeting_types (id, name, description, duration_minutes)
            VALUES ($1, $2, $3, $4) ON CONFLICT (id) DO NOTHING
            """);
        command.Parameters.AddWithValue(meetingType.Id);
        command.Parameters.AddWithValue(meetingType.Name);
        command.Parameters.AddWithValue(meetingType.Description);
        command.Parameters.AddWithValue(meetingType.DurationMinutes);
        if (await command.ExecuteNonQueryAsync(request.HttpContext.RequestAborted) == 0)
        {
            return Results.Conflict(new
            {
                code = "meeting_type_exists",
                message = "Этот идентификатор типа встречи уже занят.",
            });
        }

        return Results.Created((string?)null, meetingType);
    }

    // PostgreSQL text cannot store NUL, so reject it here instead of failing with a server error.
    private static bool IsRequiredText(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !value.Contains('\0', StringComparison.Ordinal);

    private static IResult InvalidData() => Results.BadRequest(new
    {
        code = "invalid_data",
        message = "Заполните идентификатор, название и описание. Длительность должна быть целым положительным числом минут.",
    });
}
