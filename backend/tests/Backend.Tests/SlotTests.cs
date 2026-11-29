using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests;

public class SlotTests(CalendarDatabase database) : IClassFixture<CalendarDatabase>
{
    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
    }

    private sealed record Slot(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
    private sealed record Window(string TimeZone, DateOnly FromDate, DateOnly ThroughDate, Slot[] Slots);

    [Theory]
    [InlineData(3, 10, 30, 10, 30, 18)]
    [InlineData(4, 0, 45, 9, 0, 17)]
    public async Task GuestSeesMoscowWindowAndOnlyFullFutureIntervals(int day, int hour, int duration,
        int firstHour, int firstMinute, int startsPerFullDay)
    {
        var offset = TimeSpan.FromHours(3);
        var now = new DateTimeOffset(2027, 6, day, hour, 0, 0, offset);
        await using var factory = database.StartServer();
        await using var server = factory.WithWebHostBuilder(host =>
            host.ConfigureServices(services => services.AddSingleton<TimeProvider>(new Clock(now))));
        using var client = server.CreateClient();
        string id = $"type-{duration}";
        using var created = await client.PostAsJsonAsync("/api/meeting-types", new { id, name = "Review", description = "Discuss", durationMinutes = duration });
        created.EnsureSuccessStatusCode();
        var window = await client.GetFromJsonAsync<Window>($"/api/meeting-types/{id}/slots");
        Assert.NotNull(window);
        Assert.Equal("Europe/Moscow", window.TimeZone);
        Assert.Equal(new DateOnly(2027, 6, day), window.FromDate);
        Assert.Equal(new DateOnly(2027, 6, day + 13), window.ThroughDate);
        var expected = Enumerable.Range(day, 14).SelectMany(d =>
            Enumerable.Range(0, startsPerFullDay)
                .Select(i => new DateTimeOffset(2027, 6, d, 9, 0, 0, offset).AddMinutes(i * 30))
                .Where(start => start > now));
        Assert.Equal(new DateTimeOffset(2027, 6, day, firstHour, firstMinute, 0, offset), window.Slots[0].StartsAt);
        Assert.Equal(expected, window.Slots.Select(s => s.StartsAt));
        Assert.All(window.Slots, s =>
        {
            Assert.Equal(offset, s.StartsAt.Offset);
            Assert.Equal(offset, s.EndsAt.Offset);
            Assert.Equal(TimeSpan.FromMinutes(duration), s.EndsAt - s.StartsAt);
        });
    }

    [Fact]
    public async Task UnknownMeetingTypeReturnsContractError()
    {
        await using var server = database.StartServer();
        using var client = server.CreateClient();
        using var response = await client.GetAsync("/api/meeting-types/missing/slots");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("meeting_type_not_found", error!["code"]);
        Assert.False(string.IsNullOrWhiteSpace(error["message"]));
    }

    [Theory]
    [InlineData("team/long")]
    [InlineData("team%2Flong")]
    public async Task LongMeetingTypeHasNoSlots(string id)
    {
        await using var server = database.StartServer();
        server.UseKestrel(0);
        using var client = server.CreateClient();
        using var created = await client.PostAsJsonAsync("/api/meeting-types", new { id, name = "Workshop", description = "All day", durationMinutes = int.MaxValue });
        created.EnsureSuccessStatusCode();
        var window = await client.GetFromJsonAsync<Window>($"/api/meeting-types/{Uri.EscapeDataString(id)}/slots");
        Assert.Empty(window!.Slots);
    }
}
