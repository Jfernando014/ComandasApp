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
