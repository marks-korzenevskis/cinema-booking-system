using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Profile
{
    public class ProfileViewModel
    {
        public string FullName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public List<OrderListItemViewModel> Orders { get; set; } = new();

        public int OrderCount => Orders.Count;

        public int TicketCount => Orders
            .Where(o => o.Status == OrderStatus.Paid)
            .Sum(o => o.SeatCount);

        public List<UpcomingTicketViewModel> UpcomingTickets { get; set; } = new();
    }
}