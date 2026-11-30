using Backend.Generated;

namespace Backend;

internal static class MoscowCalendar
{
    private const string TimeZoneId = "Europe/Moscow";
    private const int WindowDays = 14;
    private const int OpeningMinute = 9 * 60;
    private const int ClosingMinute = 18 * 60;
    private const int StartStep = 30;
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    internal static DateTimeOffset ToMoscow(DateTimeOffset instant) => TimeZoneInfo.ConvertTime(instant, Zone);

    internal static SlotWindow CreateWindow(DateTimeOffset now, int durationMinutes)
    {
        var today = DateOnly.FromDateTime(ToMoscow(now).DateTime);
        var through = today.AddDays(WindowDays - 1);
        var slots = new List<Slot>();

        for (var day = today; day <= through; day = day.AddDays(1))
        {
            for (var minute = OpeningMinute; minute <= ClosingMinute - durationMinutes; minute += StartStep)
            {
                var start = AtMoscowMidnight(day).AddMinutes(minute);
                if (start > now)
                {
                    slots.Add(new Slot { StartsAt = start, EndsAt = start.AddMinutes(durationMinutes) });
                }
            }
        }

        return new SlotWindow
        {
            TimeZone = TimeZoneId,
            FromDate = AtMoscowMidnight(today),
            ThroughDate = AtMoscowMidnight(through),
            Slots = slots,
        };
    }

    private static DateTimeOffset AtMoscowMidnight(DateOnly date)
    {
        var midnight = date.ToDateTime(TimeOnly.MinValue);
        return new DateTimeOffset(midnight, Zone.GetUtcOffset(midnight));
    }
}
