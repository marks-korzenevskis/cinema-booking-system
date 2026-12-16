namespace CinemaBookingSystem.ViewModels.Cart
{
    public class CartViewModel
    {
        public List<CartGroupViewModel> Groups { get; set; } = new();

        // Riga time, for display.
        public DateTime? HeldUntil { get; set; }

        // UTC, will be used by the countdown timer later.
        public DateTime? ExpiresAtUtc { get; set; }

        public int SeatCount => Groups.Sum(g => g.Items.Count);

        public decimal Total => Groups.Sum(g => g.Subtotal);
    }
}