namespace CinemaBookingSystem.ViewModels.Admin.Movies
{
    public class MovieDetailsViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int DurationMinutes { get; set; }

        public DateOnly ReleaseDate { get; set; }

        public string? PosterUrl { get; set; }

        public string AgeRating { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public List<string> Genres { get; set; } = new();

        public List<MovieDetailsScreeningViewModel> Screenings { get; set; } = new();
    }

    public class MovieDetailsScreeningViewModel
    {
        public string HallName { get; set; } = string.Empty;

        // Riga time, for display.
        public DateTime StartTime { get; set; }

        public DateTime EndTime { get; set; }

        public decimal StandardPrice { get; set; }

        public decimal VipPrice { get; set; }

        public int SoldSeats { get; set; }

        public int TotalSeats { get; set; }

        public int OccupancyPercent =>
            TotalSeats == 0 ? 0 : SoldSeats * 100 / TotalSeats;
    }
}