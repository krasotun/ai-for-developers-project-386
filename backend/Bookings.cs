using Backend.Generated;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Globalization;

namespace Backend;

internal sealed class BookingsOperations(
    NpgsqlDataSource database, TimeProvider clock, IHttpContextAccessor context) : IBookingsController
{
    public async Task<ActionResult<ICollection<Booking>>> ListUpcomingBookingsAsync(CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            SELECT b.id, b.meeting_type_id, m.name, b.starts_at, b.ends_at
            FROM bookings b
            JOIN meeting_types m ON m.id = b.meeting_type_id
            WHERE b.starts_at > $1
            ORDER BY b.starts_at
            """);
        command.Parameters.AddWithValue(clock.GetUtcNow().UtcDateTime);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var bookings = new List<Booking>();
        while (await reader.ReadAsync(cancellationToken))
        {
            bookings.Add(new Booking
            {
                Id = reader.GetGuid(0).ToString(),
                MeetingTypeId = reader.GetString(1),
                MeetingTypeName = reader.GetString(2),
                StartsAt = MoscowCalendar.ToMoscow(reader.GetFieldValue<DateTimeOffset>(3)),
                EndsAt = MoscowCalendar.ToMoscow(reader.GetFieldValue<DateTimeOffset>(4)),
            });
        }

        CalendarResponse.SetRefresh(context.HttpContext!.Response, clock.GetUtcNow(), bookings.FirstOrDefault()?.StartsAt);
        return new OkObjectResult(bookings);
    }

    public async Task<ActionResult<Booking>> CreateBookingAsync(
        BookingRequest body, CancellationToken cancellationToken)
    {
        if (body.AdditionalProperties.Count != 0 || body.MeetingTypeId.Contains('\0', StringComparison.Ordinal)
            || !TryReadStart(body.StartsAt, out var requestedStart, out var hasFraction))
        {
            return ApiErrors.InvalidData(ApiErrors.InvalidBookingDataMessage);
        }

        var meetingType = await FindMeetingTypeAsync(body.MeetingTypeId, cancellationToken);
        if (meetingType is not { } type)
        {
            return ApiErrors.MeetingTypeNotFound();
        }

        if (hasFraction || MoscowCalendar.FindSlot(clock.GetUtcNow(), type.DurationMinutes, requestedStart) is not { } slot)
        {
            return new BadRequestObjectResult(new InvalidStartError
            {
                Code = InvalidStartErrorCode.Invalid_start,
                Message = "Это время недоступно. Выберите другой слот.",
            });
        }

        var id = Guid.NewGuid();
        await using var command = database.CreateCommand("""
            INSERT INTO bookings (id, meeting_type_id, starts_at, ends_at) VALUES ($1, $2, $3, $4)
            ON CONFLICT ON CONSTRAINT bookings_non_overlapping DO NOTHING
            """);
        command.Parameters.AddWithValue(id);
        command.Parameters.AddWithValue(body.MeetingTypeId);
        command.Parameters.AddWithValue(slot.StartsAt.UtcDateTime);
        command.Parameters.AddWithValue(slot.EndsAt.UtcDateTime);

        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            return new ConflictObjectResult(new SlotTakenError
            {
                Code = SlotTakenErrorCode.Slot_taken,
                Message = "Это время уже занято. Выберите другой слот",
            });
        }

        return new ObjectResult(new Booking
        {
            Id = id.ToString(),
            MeetingTypeId = body.MeetingTypeId,
            MeetingTypeName = type.Name,
            StartsAt = slot.StartsAt,
            EndsAt = slot.EndsAt,
        })
        {
            StatusCode = StatusCodes.Status201Created,
        };
    }

    private async Task<(string Name, int DurationMinutes)?> FindMeetingTypeAsync(
        string id, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            SELECT name, COALESCE(duration_minutes_bigint, duration_minutes)::integer
            FROM meeting_types WHERE id = $1
            """);
        command.Parameters.AddWithValue(id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? (reader.GetString(0), reader.GetInt32(1)) : null;
    }

    private static bool TryReadStart(string text, out DateTimeOffset instant, out bool hasFraction)
    {
        // The request schema validates the structure. Parse the wall time and numeric offset
        // separately because DateTimeOffset only accepts offsets between -14:00 and +14:00.
        instant = default;
        hasFraction = false;
        if (!DateTimeOffset.TryParseExact(text[..19].Replace('t', 'T'), "yyyy-MM-dd'T'HH:mm:ss",
                CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var wallTime))
        {
            return false;
        }

        var utcDesignator = text[^1] is 'Z' or 'z';
        var offsetStart = text.Length - (utcDesignator ? 1 : 6);
        if (offsetStart > 19)
        {
            // Even a nonzero digit below .NET tick precision puts the instant off-grid.
            hasFraction = text.AsSpan(20, offsetStart - 20).ContainsAnyExcept('0');
        }

        if (utcDesignator)
        {
            instant = wallTime;
            return true;
        }

        var hours = int.Parse(text.AsSpan(offsetStart + 1, 2), CultureInfo.InvariantCulture);
        var minutes = int.Parse(text.AsSpan(offsetStart + 4, 2), CultureInfo.InvariantCulture);
        var sign = text[offsetStart] == '+' ? -1 : 1;
        var ticks = wallTime.Ticks + TimeSpan.TicksPerMinute * sign * (hours * 60 + minutes);
        if (hours > 23 || minutes > 59 || ticks < DateTimeOffset.MinValue.Ticks || ticks > DateTimeOffset.MaxValue.Ticks)
        {
            return false;
        }

        instant = new DateTimeOffset(ticks, TimeSpan.Zero);
        return true;
    }
}
