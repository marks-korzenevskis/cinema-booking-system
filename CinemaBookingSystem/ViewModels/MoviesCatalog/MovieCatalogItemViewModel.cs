
namespace CinemaBookingSystem.ViewModels.MoviesCatalog
{
    public class MovieCatalogItemViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public DateOnly ReleaseDate { get; set; }

        public string AgeRating { get; set; } = string.Empty;

        public string? PosterUrl { get; set; }

        public List<string> GenreNames { get; set; } = new();

        public bool HasUpcomingScreenings { get; set; }
    }
}
