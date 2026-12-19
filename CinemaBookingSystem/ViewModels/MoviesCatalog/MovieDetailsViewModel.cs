namespace CinemaBookingSystem.ViewModels.MovieCatalog
{
    public class MovieDetailsViewModel
    {
        // Movie information
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DurationMinutes { get; set; }
        public DateOnly ReleaseDate { get; set; }
        public string? PosterUrl { get; set; }
        public string AgeRating { get; set; } = string.Empty;

        // Movie genres
        public List<string> Genres { get; set; } = new();

        // Upcoming screenings
        public List<MovieDetailsScreeningViewModel> Screenings { get; set; } = new();
    }

    public class MovieDetailsScreeningViewModel
    {
        public int Id { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public string CinemaHallName { get; set; } = string.Empty;
        public decimal StandardPrice { get; set; }
        public decimal VipPrice { get; set; }
        public int TotalSeats { get; set; }
        public int AvailableSeats { get; set; }
        public int TakenSeats => TotalSeats - AvailableSeats;
        public int TakenPercent =>
            TotalSeats == 0 ? 0 : TakenSeats * 100 / TotalSeats;
    }
}
