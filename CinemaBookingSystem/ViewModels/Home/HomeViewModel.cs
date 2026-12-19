namespace CinemaBookingSystem.ViewModels.Home
{
    public class HomeViewModel
    {
        public List<NowShowingMovieViewModel> NowShowingMovies { get; set; } = new();
    }

    public class NowShowingMovieViewModel
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? PosterUrl { get; set; }
        public List<string> GenreNames { get; set; } = new();
        public DateTime NextScreeningTime { get; set; }   // Riga time
    }

}
