using Backend.Generated;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Backend;

internal sealed class MeetingTypesOperations(NpgsqlDataSource database, TimeProvider clock) : IMeetingTypesController
{
    public async Task<ActionResult<MeetingType>> CreateMeetingTypeAsync(
        MeetingType body, CancellationToken cancellationToken)
    {
        // PostgreSQL text cannot store NUL, so reject it here instead of failing with a server error.
        if (ContainsNullCharacter(body))
        {
            return ApiErrors.InvalidData();
        }

        await using var command = database.CreateCommand("""
            INSERT INTO meeting_types (id, name, description, duration_minutes)
            VALUES ($1, $2, $3, $4) ON CONFLICT (id) DO NOTHING
            """);
        command.Parameters.AddWithValue(body.Id);
        command.Parameters.AddWithValue(body.Name);
        command.Parameters.AddWithValue(body.Description);
        command.Parameters.AddWithValue(body.DurationMinutes);
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
        {
            return new ConflictObjectResult(new MeetingTypeExistsError
            {
                Code = MeetingTypeExistsErrorCode.Meeting_type_exists,
                Message = "Этот идентификатор типа встречи уже занят.",
            });
        }

        return new ObjectResult(body) { StatusCode = StatusCodes.Status201Created };
    }

    public async Task<ActionResult<ICollection<MeetingType>>> ListMeetingTypesAsync(
        CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("""
            SELECT id, name, description, duration_minutes FROM meeting_types ORDER BY id
            """);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var meetingTypes = new List<MeetingType>();
        while (await reader.ReadAsync(cancellationToken))
        {
            meetingTypes.Add(new MeetingType
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                Description = reader.GetString(2),
                DurationMinutes = reader.GetInt32(3),
            });
        }

        return meetingTypes;
    }

    public async Task<ActionResult<SlotWindow>> ListSlotsAsync(string id, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand("SELECT duration_minutes FROM meeting_types WHERE id = $1");
        command.Parameters.AddWithValue(id);
        if (await command.ExecuteScalarAsync(cancellationToken) is not int durationMinutes)
        {
            return ApiErrors.MeetingTypeNotFound();
        }

        var window = MoscowCalendar.CreateWindow(clock.GetUtcNow(), durationMinutes);
        if (window.Slots.Count == 0)
        {
            return window;
        }

        await using var occupiedCommand = database.CreateCommand("""
            SELECT starts_at, ends_at FROM bookings
            WHERE tstzrange(starts_at, ends_at, '[)') && tstzrange($1, $2, '[)')
            """);
        occupiedCommand.Parameters.AddWithValue(window.Slots.First().StartsAt.UtcDateTime);
        occupiedCommand.Parameters.AddWithValue(window.Slots.Last().EndsAt.UtcDateTime);
        await using var reader = await occupiedCommand.ExecuteReaderAsync(cancellationToken);
        var occupied = new List<(DateTimeOffset Start, DateTimeOffset End)>();
        while (await reader.ReadAsync(cancellationToken))
        {
            occupied.Add((reader.GetDateTime(0), reader.GetDateTime(1)));
        }

        window.Slots = window.Slots.Where(slot =>
            !occupied.Any(booking => slot.StartsAt < booking.End && booking.Start < slot.EndsAt)).ToList();
        return window;
    }

    private static bool ContainsNullCharacter(MeetingType body) =>
        body.Id.Contains('\0', StringComparison.Ordinal)
        || body.Name.Contains('\0', StringComparison.Ordinal)
        || body.Description.Contains('\0', StringComparison.Ordinal);
}
