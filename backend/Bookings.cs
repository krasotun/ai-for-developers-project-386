using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Npgsql;

internal static partial class Bookings
{
    private sealed record Request(string MeetingTypeId, string StartsAt);
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    internal static async Task<IResult> CreateAsync(HttpRequest request, NpgsqlDataSource database, TimeProvider clock, CancellationToken cancellationToken)
    {
        Request? data;
        try
        {
            data = await JsonSerializer.DeserializeAsync<Request>(request.Body, Json, cancellationToken);
        }
        catch (JsonException)
        {
            return InvalidData();
        }
        if (data is null || string.IsNullOrWhiteSpace(data.MeetingTypeId) || data.MeetingTypeId.Contains('\0') ||
            !TryReadStart(data.StartsAt, out long utcTicks, out bool fractional))
        {
            return InvalidData();
        }
        await using var lookup = database.CreateCommand("SELECT name, duration_minutes FROM meeting_types WHERE id = $1");
        lookup.Parameters.AddWithValue(data.MeetingTypeId);
        await using var reader = await lookup.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return Results.NotFound(new { code = "meeting_type_not_found", message = "Тип встречи не найден." });
        }
        string name = reader.GetString(0);
        int duration = reader.GetInt32(1);
        await reader.CloseAsync();
        // Serialize competing writers before checking the clock and exclusion constraint.
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var calendarLock = new NpgsqlCommand("SELECT pg_advisory_xact_lock(386, 2)", connection, transaction);
        await calendarLock.ExecuteNonQueryAsync(cancellationToken);
        var now = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Availability.Moscow);
        var today = DateOnly.FromDateTime(now.DateTime);
        var slot = fractional ? null : Availability.Candidates(today, today.AddDays(13), duration, now).FirstOrDefault(s => s.StartsAt.UtcTicks == utcTicks);
        if (slot is null)
        {
            return Results.BadRequest(new { code = "invalid_start", message = "Выберите другой слот." });
        }
        var id = Guid.NewGuid();
        await using var insert = new NpgsqlCommand("INSERT INTO bookings (id, meeting_type_id, starts_at, ends_at) VALUES ($1, $2, $3, $4) ON CONFLICT DO NOTHING", connection, transaction);
        insert.Parameters.AddWithValue(id);
        insert.Parameters.AddWithValue(data.MeetingTypeId);
        insert.Parameters.AddWithValue(slot.StartsAt.UtcDateTime);
        insert.Parameters.AddWithValue(slot.EndsAt.UtcDateTime);
        if (await insert.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            return Results.Conflict(new { code = "slot_taken", message = "Это время уже занято. Выберите другой слот" });
        }
        await transaction.CommitAsync(cancellationToken);
        return Results.Created((string?)null, new { id, data.MeetingTypeId, meetingTypeName = name, slot.StartsAt, slot.EndsAt });
    }

    [GeneratedRegex(@"\A(?<date>[0-9]{4}-[0-9]{2}-[0-9]{2}[Tt][0-9]{2}:[0-9]{2}:[0-9]{2})(?:\.(?<fraction>[0-9]+))?(?:[Zz]|(?<sign>[+-])(?<hours>[01][0-9]|2[0-3]):(?<minutes>[0-5][0-9]))\z")]
    private static partial Regex Timestamp();

    private static bool TryReadStart(string? value, out long utcTicks, out bool fractional)
    {
        utcTicks = 0;
        fractional = false;
        var groups = Timestamp().Match(value ?? "").Groups;
        if (!DateTime.TryParseExact(groups["date"].Value.ToUpperInvariant(), "yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var local))
        {
            return false;
        }
        utcTicks = local.Ticks;
        if (groups["sign"].Success)
        {
            int hours = int.Parse(groups["hours"].ValueSpan, CultureInfo.InvariantCulture);
            int minutes = int.Parse(groups["minutes"].ValueSpan, CultureInfo.InvariantCulture);
            utcTicks -= (groups["sign"].Value == "+" ? 1 : -1) * new TimeSpan(hours, minutes, 0).Ticks;
        }
        // Every legal start is a whole second. Never round arbitrary RFC 3339 precision to ticks.
        fractional = groups["fraction"].ValueSpan.ContainsAnyExcept('0');
        return true;
    }

    private static IResult InvalidData() => Results.BadRequest(new { code = "invalid_data", message = "Укажите тип встречи и время со смещением." });
}
