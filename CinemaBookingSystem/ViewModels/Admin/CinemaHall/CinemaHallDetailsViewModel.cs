using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.CinemaHall
{
    public class CinemaHallDetailsViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public int TotalSeats { get; set; }

        public int StandardSeats { get; set; }

        public int VipSeats { get; set; }

        public int TotalScreenings { get; set; }
        public List<Seat> Seats { get; set; } = new();
    }
}
