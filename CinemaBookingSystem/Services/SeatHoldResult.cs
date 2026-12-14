namespace CinemaBookingSystem.Services
{
    public class SeatHoldResult
    {
        public bool Success { get; private init; }

        public string? Error { get; private init; }

        public static SeatHoldResult Ok() =>
            new() { Success = true };

        public static SeatHoldResult Fail(string error) =>
            new() { Error = error };
    }
}