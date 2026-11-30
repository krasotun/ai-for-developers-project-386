using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Backend.Tests;

public class GuestSlotsTests(CalendarDatabase database) : IClassFixture<CalendarDatabase>
{
    [Fact]
    public async Task WindowUsesMoscowDatesAndOnlyListsFutureSlotsWithinWorkHours()
    {
        var clock = new CalendarClock(new DateTimeOffset(2027, 6, 3, 7, 0, 0, TimeSpan.Zero));
        await using var server = database.StartServer().WithWebHostBuilder(host =>
            host.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        using var client = server.CreateClient();

        await CreateMeetingTypeAsync(client, "long", 45);
        await CreateMeetingTypeAsync(client, "short", 30);
        await CreateMeetingTypeAsync(client, "oversize", int.MaxValue);

        var window = await GetWindowAsync(client, "long");
        Assert.Equal("Europe/Moscow", window.TimeZone);
        Assert.Equal("2027-06-03", window.FromDate);
        Assert.Equal("2027-06-16", window.ThroughDate);
        Assert.Equal("2027-06-03T10:30:00+03:00", window.Slots[0].StartsAt);
        Assert.Equal("2027-06-16T17:00:00+03:00", window.Slots[^1].StartsAt);
        Assert.Equal(window.Slots.OrderBy(slot => slot.StartsAt, StringComparer.Ordinal), window.Slots);
        Assert.Contains(new SlotData("2027-06-04T09:30:00+03:00", "2027-06-04T10:15:00+03:00"), window.Slots);
        Assert.DoesNotContain(window.Slots, slot => slot.StartsAt == "2027-06-04T17:30:00+03:00");

        var shortWindow = await GetWindowAsync(client, "short");
        Assert.Contains(new SlotData("2027-06-04T17:30:00+03:00", "2027-06-04T18:00:00+03:00"), shortWindow.Slots);
        Assert.Empty((await GetWindowAsync(client, "oversize")).Slots);

        clock.Now = new DateTimeOffset(2027, 6, 3, 21, 0, 0, TimeSpan.Zero);
        var nextWindow = await GetWindowAsync(client, "long");
        Assert.Equal("2027-06-04", nextWindow.FromDate);
        Assert.Equal("2027-06-17", nextWindow.ThroughDate);
        Assert.Equal("2027-06-04T09:00:00+03:00", nextWindow.Slots[0].StartsAt);
    }

    [Fact]
    public async Task MissingMeetingTypeReturnsContractError()
    {
        await using var server = database.StartServer();
        using var client = server.CreateClient();
        using var response = await client.GetAsync("/api/meeting-types/missing/slots");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.NotNull(error);
        Assert.Equal("meeting_type_not_found", error["code"]);
        Assert.False(string.IsNullOrWhiteSpace(error["message"]));
    }

    private static async Task CreateMeetingTypeAsync(HttpClient client, string id, int durationMinutes)
    {
        using var response = await client.PostAsJsonAsync("/api/meeting-types",
            new { id, name = id, description = "Meeting description", durationMinutes });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<WindowData> GetWindowAsync(HttpClient client, string id)
    {
        var window = await client.GetFromJsonAsync<WindowData>($"/api/meeting-types/{id}/slots");
        Assert.NotNull(window);
        return window;
    }

    private sealed record SlotData(string StartsAt, string EndsAt);

    private sealed record WindowData(string TimeZone, string FromDate, string ThroughDate, SlotData[] Slots);

    private sealed class CalendarClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
