using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Profile
{
    public class UpcomingTicketViewModel
    {
        public int OrderId { get; set; }

        public string MovieTitle { get; set; } = string.Empty;

        public string CinemaHallName { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public List<UpcomingSeatViewModel> Seats { get; set; } = new();
    }

    public class UpcomingSeatViewModel
    {
        public string SeatLabel { get; set; } = string.Empty;

        public SeatType SeatType { get; set; }
    }
}