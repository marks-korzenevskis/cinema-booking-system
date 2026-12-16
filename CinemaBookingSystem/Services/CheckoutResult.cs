namespace CinemaBookingSystem.Services
{
    public class CheckoutResult
    {
        public bool Success { get; private init; }

        public string? Error { get; private init; }

        public int? OrderId { get; private init; }

        public static CheckoutResult Ok(int orderId) =>
            new() { Success = true, OrderId = orderId };

        public static CheckoutResult Fail(string error) =>
            new() { Error = error };
    }
}