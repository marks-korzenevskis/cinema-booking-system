using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Profile
{
    public class OrderListItemViewModel
    {
        public int OrderId { get; set; }

        public DateTime OrderDate { get; set; }

        public OrderStatus Status { get; set; }

        public int SeatCount { get; set; }

        public decimal TotalAmount { get; set; }
    }
}