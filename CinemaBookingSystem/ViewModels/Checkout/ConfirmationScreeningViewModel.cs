namespace CinemaBookingSystem.ViewModels.Checkout
{
    public class ConfirmationScreeningViewModel
    {
        public string MovieTitle { get; set; } = string.Empty;

        public string CinemaHallName { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public List<ConfirmationTicketViewModel> Tickets { get; set; } = new();
    }
}