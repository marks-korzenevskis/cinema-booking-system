
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaBookingSystem.ViewModels.MoviesCatalog
{
    public class MovieCatalogViewModel
    {
        public int TotalCatalogMovies { get; set; }
        // Movies
        public List<MovieCatalogItemViewModel> Movies { get; set; } = new();

        // Search
        public string? SearchTerm { get; set; }

        // Filters
        public List<int> SelectedGenreIds { get; set; } = new();
        public List<string> SelectedAgeRatings { get; set; } = new();
        public int? ReleaseYearFrom { get; set; }
        public int? ReleaseYearTo { get; set; }

        public string ScreeningAvailability { get; set; } = "all";

        // Filter options
        public List<SelectListItem> GenreOptions { get; set; } = new();
        public List<SelectListItem> AgeRatingOptions { get; set; } = new();
        public List<SelectListItem> AvailableReleaseYears { get; set; } = new();

        // Sorting
        public string SortOrder { get; set; } = "title_asc";

        // Pagination
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 12;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }
}
