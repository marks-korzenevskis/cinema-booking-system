namespace CinemaBookingSystem.Services
{
    public class OrderResult
    {
        public bool Success { get; private init; }

        public bool NotFound { get; private init; }

        public string? Error { get; private init; }

        public static OrderResult Ok() =>
            new() { Success = true };

        public static OrderResult Fail(string error) =>
            new() { Error = error };

        public static OrderResult Missing() =>
            new() { NotFound = true };
    }
}