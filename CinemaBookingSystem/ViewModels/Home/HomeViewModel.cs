namespace CinemaBookingSystem.ViewModels.Home
{
    public class HomeViewModel
    {
        public List<FeaturedMovieViewModel> FeaturedMovies { get; set; } = new();

        public List<UpcomingScreeningViewModel> UpcomingScreenings { get; set; } = new();
    }

    public class FeaturedMovieViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public List<string> GenreNames { get; set; } = new();
        public bool HasUpcomingScreenings { get; set; }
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
