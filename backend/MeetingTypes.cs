using Backend.Generated;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Backend;

internal static class ApiErrors
{
    internal const string InvalidDataMessage =
        "Заполните идентификатор, название и описание. Длительность должна быть целым положительным числом минут.";

    internal static ActionResult InvalidData() => new BadRequestObjectResult(new InvalidDataError
    {
        Code = InvalidDataErrorCode.Invalid_data,
        Message = InvalidDataMessage,
    });
}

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
            return new NotFoundObjectResult(new MeetingTypeNotFoundError
            {
                Code = MeetingTypeNotFoundErrorCode.Meeting_type_not_found,
                Message = "Тип встречи не найден.",
            });
        }

        return MoscowCalendar.CreateWindow(clock.GetUtcNow(), durationMinutes);
    }

    private static bool ContainsNullCharacter(MeetingType body) =>
        body.Id.Contains('\0', StringComparison.Ordinal)
        || body.Name.Contains('\0', StringComparison.Ordinal)
        || body.Description.Contains('\0', StringComparison.Ordinal);
}
