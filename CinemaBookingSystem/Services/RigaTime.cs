namespace CinemaBookingSystem.Services
{
    public static class RigaTime
    {
        private static readonly TimeZoneInfo TimeZone = FindTimeZone();

        public static DateTime FromUtc(DateTime utcTime)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(utcTime, DateTimeKind.Utc),
                TimeZone);
        }

        public static DateTime ToUtc(DateTime rigaTime)
        {
            return TimeZoneInfo.ConvertTimeToUtc(
                DateTime.SpecifyKind(rigaTime, DateTimeKind.Unspecified),
                TimeZone);
        }

        private static TimeZoneInfo FindTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Europe/Riga");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time");
            }
        }
    }
}