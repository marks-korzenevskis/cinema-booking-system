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