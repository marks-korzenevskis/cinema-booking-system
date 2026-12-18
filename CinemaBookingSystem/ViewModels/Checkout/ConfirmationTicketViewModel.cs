using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Checkout
{
    public class ConfirmationTicketViewModel
    {
        public string SeatLabel { get; set; } = string.Empty;

        public SeatType SeatType { get; set; }

        public decimal Price { get; set; }

        public Guid TicketCode { get; set; }
    }
}