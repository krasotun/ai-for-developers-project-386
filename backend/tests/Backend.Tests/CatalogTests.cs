using System.Net.Http.Json;

namespace Backend.Tests;

public class CatalogTests(CalendarDatabase database) : IClassFixture<CalendarDatabase>
{
    private sealed record TypeData(string Id, string Name, string Description, int DurationMinutes);

    [Fact]
    public async Task CatalogShowsCreatedTypesWithTheirDetails()
    {
        const string path = "/api/meeting-types";
        await using var server = database.StartServer();
        using var client = server.CreateClient();
        Assert.Empty((await client.GetFromJsonAsync<TypeData[]>(path))!);
        TypeData[] types = [new("intro", "Intro", "Meet the team", 30), new("consult", "Consultation", "Discuss a question", 45)];
        foreach (var type in types)
        {
            using var created = await client.PostAsJsonAsync(path, type);
            created.EnsureSuccessStatusCode();
        }
        Assert.Equivalent(types, await client.GetFromJsonAsync<TypeData[]>(path), strict: true);
    }
}
