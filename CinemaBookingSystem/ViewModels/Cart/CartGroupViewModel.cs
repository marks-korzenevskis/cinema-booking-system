namespace CinemaBookingSystem.ViewModels.Cart
{
    public class CartGroupViewModel
    {
        public int ScreeningId { get; set; }

        public string MovieTitle { get; set; } = string.Empty;

        public string? PosterUrl { get; set; }

        public string CinemaHallName { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public List<CartItemViewModel> Items { get; set; } = new();

        public decimal Subtotal => Items.Sum(i => i.Price);
    }
}