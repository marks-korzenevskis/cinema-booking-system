namespace CinemaBookingSystem.ViewModels.Home
{
    public class HomeViewModel
    {
        public List<NowShowingMovieViewModel> NowShowingMovies { get; set; } = new();

        public List<UpcomingScreeningViewModel> UpcomingScreenings { get; set; } = new();
    }

    public class NowShowingMovieViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public List<string> GenreNames { get; set; } = new();
        public DateTime NextScreeningTime { get; set; }   // Riga time
    }

    public class UpcomingScreeningViewModel
    {
        public int Id { get; set; }
        public string MovieTitle { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public DateTime StartTime { get; set; }
        public string CinemaHallName { get; set; } = string.Empty;
        public decimal StandardPrice { get; set; }
    }
}
