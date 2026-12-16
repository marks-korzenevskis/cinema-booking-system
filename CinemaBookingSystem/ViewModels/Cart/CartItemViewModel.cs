using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Cart
{
    public class CartItemViewModel
    {
        public int HoldId { get; set; }

        public string SeatLabel { get; set; } = string.Empty;

        public SeatType SeatType { get; set; }

        public decimal Price { get; set; }
    }
}