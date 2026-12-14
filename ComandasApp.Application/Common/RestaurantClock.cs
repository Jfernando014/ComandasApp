namespace ComandasApp.Application.Common
{
    public static class RestaurantClock
    {
        private static readonly TimeZoneInfo ColombiaTimeZone = ResolveColombiaTimeZone();

        public static DateOnly Today()
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ColombiaTimeZone);
            return DateOnly.FromDateTime(localNow);
        }

        public static DateTime ToLocalDateTime(DateTime utcDateTime)
        {
            var utc = utcDateTime.Kind == DateTimeKind.Utc
                ? utcDateTime
                : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);

            return TimeZoneInfo.ConvertTimeFromUtc(utc, ColombiaTimeZone);
        }

        public static (DateTime UtcStart, DateTime UtcEnd) GetUtcRangeForDate(DateOnly localDate)
        {
            return GetUtcRangeForDateSpan(localDate, localDate);
        }

        public static (DateTime UtcStart, DateTime UtcEnd) GetUtcRangeForDateSpan(DateOnly startDateInclusive, DateOnly endDateInclusive)
        {
            var localStart = startDateInclusive.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            var localEndExclusive = endDateInclusive.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

            var utcStart = TimeZoneInfo.ConvertTimeToUtc(localStart, ColombiaTimeZone);
            var utcEnd = TimeZoneInfo.ConvertTimeToUtc(localEndExclusive, ColombiaTimeZone);
            return (utcStart, utcEnd);
        }

        public static DateOnly GetWeekStart(DateOnly date)
        {
            var diff = ((int)date.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            return date.AddDays(-diff);
        }

        private static TimeZoneInfo ResolveColombiaTimeZone()
        {
            foreach (var id in new[] { "America/Bogota", "SA Pacific Standard Time" })
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById(id);
                }
                catch (TimeZoneNotFoundException)
                {
                }
                catch (InvalidTimeZoneException)
                {
                }
            }

            return TimeZoneInfo.CreateCustomTimeZone("COT", TimeSpan.FromHours(-5), "Colombia Time", "Colombia Time");
        }
    }
}
