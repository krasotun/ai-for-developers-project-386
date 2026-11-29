using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Backend.Tests;

public class BookingTests : IAsyncLifetime
{
    private readonly CalendarDatabase database = new();
    public Task InitializeAsync() => database.InitializeAsync();
    public Task DisposeAsync() => database.DisposeAsync();

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2027, 6, 3, 6, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private readonly Clock clock = new();

    private WebApplicationFactory<Program> StartServer() => database.StartServer().WithWebHostBuilder(host =>
        host.ConfigureServices(services => services.AddSingleton<TimeProvider>(clock)));

    private static async Task CreateType(HttpClient client, string id, int duration)
    {
        using var response = await client.PostAsJsonAsync("/api/meeting-types", new { id, name = "Consult", description = "Discuss", durationMinutes = duration });
        response.EnsureSuccessStatusCode();
    }

    private static Task<HttpResponseMessage> Book(HttpClient client, string id, string start) =>
        client.PostAsJsonAsync("/api/bookings", new { meetingTypeId = id, startsAt = start });

    [Fact]
    public async Task GuestConfirmsWithoutContactsAndReceivesMoscowInterval()
    {
        await using var server = StartServer();
        using var client = server.CreateClient();
        await CreateType(client, "consult", 45);
        using var response = await Book(client, "consult", "2027-06-03T07:00:00Z");
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.False(string.IsNullOrWhiteSpace(booking!["id"]));
        Assert.Equal("consult", booking["meetingTypeId"]);
        Assert.Equal("Consult", booking["meetingTypeName"]);
        Assert.Equal("2027-06-03T10:00:00+03:00", booking["startsAt"]);
        Assert.Equal("2027-06-03T10:45:00+03:00", booking["endsAt"]);
    }

    [Theory]
    [InlineData("2027-06-03T10:00:00", "invalid_data")]
    [InlineData("2027-06-03 10:00:00+03:00", "invalid_data")]
    [InlineData("2027-06-03T10:00+03:00", "invalid_data")]
    [InlineData("2027-06-31T10:00:00+03:00", "invalid_data")]
    [InlineData("2027-06-03T10:00:00+24:00", "invalid_data")]
    [InlineData("2027-06-03T10:00:00.00000000000001+03:00", "invalid_start")]
    [InlineData("2027-06-03T09:59:59.999999999+03:00", "invalid_start")]
    [InlineData("2027-06-03T09:00:00+03:00", "invalid_start")]
    [InlineData("2027-06-03T08:30:00+03:00", "invalid_start")]
    [InlineData("2027-06-04T08:30:00+03:00", "invalid_start")]
    [InlineData("2027-06-04T09:15:00+03:00", "invalid_start")]
    [InlineData("2027-06-17T09:00:00+03:00", "invalid_start")]
    [InlineData("2027-06-03T17:30:00+03:00", "invalid_start")]
    public async Task RejectsInvalidTimeWithoutReserving(string start, string code)
    {
        await using var server = StartServer();
        using var client = server.CreateClient();
        await CreateType(client, "consult", 45);
        using var rejected = await Book(client, "consult", start);
        await AssertError(rejected, HttpStatusCode.BadRequest, code);
        using var valid = await Book(client, "consult", "2027-06-04T02:00:00.00000000000+19:00");
        Assert.Equal(HttpStatusCode.Created, valid.StatusCode);
    }

    private sealed record Interval(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
    private sealed record Window(Interval[] Slots);

    private static async Task<Interval[]> Slots(HttpClient client, string id) =>
        (await client.GetFromJsonAsync<Window>($"/api/meeting-types/{id}/slots"))!.Slots;

    [Fact]
    public async Task PreviouslyOfferedStartCannotBeConfirmedAfterItPasses()
    {
        await using var server = StartServer();
        using var guest = server.CreateClient();
        await CreateType(guest, "consult", 60);
        var start = new DateTimeOffset(2027, 6, 3, 10, 30, 0, TimeSpan.FromHours(3));
        Assert.Contains(new Interval(start, start.AddHours(1)), await Slots(guest, "consult"));
        clock.Now = start.AddMinutes(1).ToUniversalTime();
        using var late = await Book(guest, "consult", "2027-06-03T10:30:00+03:00");
        await AssertError(late, HttpStatusCode.BadRequest, "invalid_start");
        using var next = await Book(guest, "consult", "2027-06-03T11:00:00+03:00");
        Assert.Equal(HttpStatusCode.Created, next.StatusCode);
    }

    [Fact]
    public async Task SimultaneousOverlappingConfirmationsHaveOneWinnerForTheWholeCalendar()
    {
        await using var server = StartServer();
        server.UseKestrel(0);
        using var first = server.CreateClient();
        using var second = server.CreateClient();
        await CreateType(first, "long", 60);
        await CreateType(second, "short", 30);
        var longSlots = await Slots(first, "long");
        var shortSlots = await Slots(second, "short");
        var ten = new DateTimeOffset(2027, 6, 3, 10, 0, 0, TimeSpan.FromHours(3));
        Assert.Contains(new Interval(ten, ten.AddHours(1)), longSlots);
        Assert.Contains(new Interval(ten.AddMinutes(30), ten.AddHours(1)), shortSlots);
        var responses = await Task.WhenAll(Book(first, "long", "2027-06-03T10:00:00+03:00"), Book(second, "short", "2027-06-03T10:30:00+03:00"));
        using var created = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        using var conflict = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        await AssertError(conflict, HttpStatusCode.Conflict, "slot_taken");
        var winner = await created.Content.ReadFromJsonAsync<Interval>();
        bool Free(Interval slot) => slot.EndsAt <= winner!.StartsAt || slot.StartsAt >= winner.EndsAt;
        Assert.Equal(longSlots.Where(Free), await Slots(first, "long"));
        Assert.Equal(shortSlots.Where(Free), await Slots(second, "short"));
    }

    [Fact]
    public async Task RestartPreservesConflictButAllowsBookingAtPreviousEnd()
    {
        await using (var server = StartServer())
        {
            using var client = server.CreateClient();
            await CreateType(client, "long", 60);
            await CreateType(client, "short", 30);
            using var created = await Book(client, "long", "2027-06-03T10:00:00+03:00");
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }
        await using var restarted = StartServer();
        using var guest = restarted.CreateClient();
        using var replay = await Book(guest, "long", "2027-06-03T07:00:00Z");
        await AssertError(replay, HttpStatusCode.Conflict, "slot_taken");
        using var overlap = await Book(guest, "short", "2027-06-03T10:30:00+03:00");
        await AssertError(overlap, HttpStatusCode.Conflict, "slot_taken");
        using var adjacent = await Book(guest, "short", "2027-06-03T11:00:00+03:00");
        Assert.Equal(HttpStatusCode.Created, adjacent.StatusCode);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("{\"meetingTypeId\":false,\"startsAt\":123}")]
    [InlineData("{\"MeetingTypeId\":\"consult\",\"startsAt\":\"2027-06-03T07:00:00Z\"}")]
    [InlineData("{\"meetingTypeId\":\"consult\",\"startsAt\":\"2027-06-03T07:00:00Z\",\"endsAt\":\"2027-06-03T09:00:00Z\"}")]
    public async Task MalformedBodyAndUnknownTypeCreateNothing(string json)
    {
        await using var server = StartServer();
        using var client = server.CreateClient();
        await CreateType(client, "consult", 45);
        var before = await Slots(client, "consult");
        using var body = new StringContent(json, Encoding.UTF8, "application/json");
        using var invalid = await client.PostAsync("/api/bookings", body);
        await AssertError(invalid, HttpStatusCode.BadRequest, "invalid_data");
        using var unknown = await Book(client, "missing", "2027-06-03T07:00:00Z");
        await AssertError(unknown, HttpStatusCode.NotFound, "meeting_type_not_found");
        Assert.Equal(before, await Slots(client, "consult"));
    }

    private static async Task AssertError(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal(code, error!["code"]);
        Assert.False(string.IsNullOrWhiteSpace(error["message"]));
    }
}
