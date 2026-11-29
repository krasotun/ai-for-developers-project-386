using System.Net;
using System.Net.Http.Json;

namespace Backend.Tests;

public class MeetingTypeTests(CalendarDatabase database) : IClassFixture<CalendarDatabase>
{
    private const string Path = "/api/meeting-types";
    private sealed record TypeData(string Id, string Name, string Description, int DurationMinutes);

    [Theory]
    [InlineData("consult", 45)]
    [InlineData("intro", 30)]
    public async Task OwnerCanCreateMeetingType(string id, int duration)
    {
        await using var server = database.StartServer();
        using var client = server.CreateClient();
        var data = new TypeData(id, "Consultation", "Discuss a question", duration);
        using var response = await client.PostAsJsonAsync(Path, data);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(data, await response.Content.ReadFromJsonAsync<TypeData>());
    }

    [Fact]
    public async Task DuplicateIsRejectedAfterServerRestart()
    {
        var data = new TypeData("persistent", "Review", "Discuss results", 30);
        await using (var server = database.StartServer())
        using (var client = server.CreateClient())
        using (var created = await client.PostAsJsonAsync(Path, data))
        {
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        await using var restarted = database.StartServer();
        using var nextClient = restarted.CreateClient();
        using var duplicate = await nextClient.PostAsJsonAsync(Path, data with { DurationMinutes = 45 });
        await AssertErrorAsync(duplicate, HttpStatusCode.Conflict, "meeting_type_exists");
    }

    [Theory]
    [InlineData("""{""")]
    [InlineData("""{}""")]
    [InlineData("""null""")]
    [InlineData("""{"id":"ID","name":"Review","description":null,"durationMinutes":30}""")]
    [InlineData("""{"id":"ID","name":"Review","description":" ","durationMinutes":30}""")]
    [InlineData("""{"id":"ID","name":"","description":"Discuss","durationMinutes":30}""")]
    [InlineData("""{"id":"ID","name":"Review","description":"Discuss","durationMinutes":0}""")]
    [InlineData("""{"id":"ID","name":"Review","description":"Discuss","durationMinutes":-1}""")]
    [InlineData("""{"id":"ID","name":"Review","description":"Discuss","durationMinutes":1.5}""")]
    [InlineData("""{"id":"ID","name":"Review","description":"Discuss","durationMinutes":"30"}""")]
    [InlineData("""{"id":"ID","name":"Review","Description":"Discuss","durationMinutes":30}""")]
    public async Task InvalidRequestLeavesIdentifierAvailable(string template)
    {
        string id = Guid.NewGuid().ToString("N");
        string json = template.Replace("ID", id, StringComparison.Ordinal);
        await using var server = database.StartServer();
        using var client = server.CreateClient();
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var rejected = await client.PostAsync(Path, content);
        await AssertErrorAsync(rejected, HttpStatusCode.BadRequest, "invalid_data");
        using var valid = await client.PostAsJsonAsync(Path, new TypeData(id, "Review", "Discuss results", 30));
        Assert.Equal(HttpStatusCode.Created, valid.StatusCode);
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.NotNull(error);
        Assert.Equal(code, error["code"]);
        Assert.False(string.IsNullOrWhiteSpace(error["message"]));
    }
}
