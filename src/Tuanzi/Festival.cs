using System.Globalization;
using System.Text.Json.Serialization;

namespace Tuanzi;

internal enum FestivalCalendar { Gregorian, Lunar, SolarTerm }

internal sealed record Festival(string Id, string Name, FestivalCalendar Calendar, int Month, int Day, string ItemId,
    int Quantity, int DeliveryDays = 7, Dictionary<int, int>? DaysByYear = null)
{
    [JsonIgnore]
    public bool ValidSchedule => Month is >= 1 and <= 12 && DeliveryDays is > 0 and <= 14 && (Calendar switch
    {
        FestivalCalendar.Gregorian => Day > 0 && Day <= DateTime.DaysInMonth(2001, Month) && DaysByYear is null,
        FestivalCalendar.Lunar => Day is > 0 and <= 29 && DaysByYear is null,
        FestivalCalendar.SolarTerm => Day == 0 && DaysByYear is { Count: > 0 }
            && DaysByYear.All(entry => entry.Key is >= 1 and <= 9999 && entry.Value > 0
                && entry.Value <= DateTime.DaysInMonth(entry.Key, Month)),
        _ => false
    });

    public string? Receipt(DateOnly today)
    {
        for (var year = today.Year; year >= Math.Max(1, today.Year - 1); year--)
            if (DateInYear(year) is { } start && today.DayNumber - start.DayNumber >= 0
                && today.DayNumber - start.DayNumber < DeliveryDays)
                return $"{Id}:{year.ToString(CultureInfo.InvariantCulture)}";
        return null;
    }

    private DateOnly? DateInYear(int year)
    {
        if (Calendar == FestivalCalendar.Gregorian) return new DateOnly(year, Month, Day);
        if (Calendar == FestivalCalendar.SolarTerm)
            return DaysByYear!.TryGetValue(year, out var day) ? new DateOnly(year, Month, day) : null;
        var calendar = new ChineseLunisolarCalendar();
        if (year < calendar.GetYear(calendar.MinSupportedDateTime) || year > calendar.GetYear(calendar.MaxSupportedDateTime))
            return null;
        var leap = calendar.GetLeapMonth(year);
        var month = leap != 0 && leap <= Month ? Month + 1 : Month;
        return DateOnly.FromDateTime(calendar.ToDateTime(year, month, Day, 0, 0, 0, 0));
    }
}
