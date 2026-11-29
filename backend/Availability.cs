using Npgsql;
using Microsoft.AspNetCore.Http.Features;

internal sealed record Slot(DateTimeOffset StartsAt, DateTimeOffset EndsAt);

internal static class Availability
{
    private static readonly TimeZoneInfo Moscow = TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");

    internal static async Task<IResult> GetAsync(string id, HttpRequest request, NpgsqlDataSource database, TimeProvider clock, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("SELECT duration_minutes FROM meeting_types WHERE id = $1");
        // Routing leaves escaped slashes in place. Read the original segment to
        // distinguish a slash from the literal characters "%2F".
        string? rawTarget = request.HttpContext.Features.Get<IHttpRequestFeature>()?.RawTarget;
        if (id.Contains("%2F", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(rawTarget))
        {
            string path = rawTarget.Split('?')[0].TrimEnd('/');
            id = Uri.UnescapeDataString(path.Split('/')[^2]);
        }
        command.Parameters.AddWithValue(id);
        if (await command.ExecuteScalarAsync(cancellationToken) is not int duration)
        {
            return Results.NotFound(new { code = "meeting_type_not_found", message = "Тип встречи не найден." });
        }

        var now = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Moscow);
        var fromDate = DateOnly.FromDateTime(now.DateTime);
        var throughDate = fromDate.AddDays(13);
        List<Slot> slots = [];
        for (var date = fromDate; date <= throughDate; date = date.AddDays(1))
        {
            var localOpen = date.ToDateTime(new TimeOnly(9, 0));
            var open = new DateTimeOffset(localOpen, Moscow.GetUtcOffset(localOpen));
            var close = open.AddHours(9);
            for (var start = open; (close - start).TotalMinutes >= duration; start = start.AddMinutes(30))
            {
                if (start > now)
                {
                    slots.Add(new(start, start.AddMinutes(duration)));
                }
            }
        }
        return Results.Ok(new { timeZone = Moscow.Id, fromDate, throughDate, slots });
    }
}
