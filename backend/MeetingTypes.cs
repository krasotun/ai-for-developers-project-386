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

internal sealed class MeetingTypesOperations(NpgsqlDataSource database) : IMeetingTypesController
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

    private static bool ContainsNullCharacter(MeetingType body) =>
        body.Id.Contains('\0', StringComparison.Ordinal)
        || body.Name.Contains('\0', StringComparison.Ordinal)
        || body.Description.Contains('\0', StringComparison.Ordinal);
}
