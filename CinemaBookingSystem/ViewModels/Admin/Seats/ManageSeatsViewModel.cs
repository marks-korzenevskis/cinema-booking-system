
using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.Seats
{
    public class ManageSeatsViewModel
    {
        public int CinemaHallId { get; set; }
        public string CinemaHallName { get; set; } = string.Empty;
        public bool IsHallActive { get; set; }

        public int TotalSeats { get; set; }
        public int StandardSeats { get; set; }
        public int VipSeats { get; set; }

        public List<Seat> Seats { get; set; } = new();
    }
}
