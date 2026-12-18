using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.Orders
{
    public class OrderListItemViewModel
    {
        public int Id { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string CustomerEmail { get; set; } = string.Empty;

        public DateTime OrderDate { get; set; }

        public int SeatCount { get; set; }

        public decimal TotalAmount { get; set; }

        public OrderStatus Status { get; set; }
    }
}