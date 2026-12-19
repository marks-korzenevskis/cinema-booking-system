namespace CinemaBookingSystem.ViewModels.Admin.Screenings
{
    public class ScreeningListItemViewModel
    {
        public int Id { get; set; }

        public string MovieTitle { get; set; } = string.Empty;

        public string CinemaHallName { get; set; } = string.Empty;

        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public decimal StandardPrice { get; set; }

        public decimal VipPrice { get; set; }

        public bool IsActive { get; set; }

        public int SoldSeats { get; set; }

        public int TotalSeats { get; set; }

        public int OccupancyPercent =>
            TotalSeats == 0 ? 0 : SoldSeats * 100 / TotalSeats;
    }
}