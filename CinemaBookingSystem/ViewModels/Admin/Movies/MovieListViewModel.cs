using CinemaBookingSystem.Models.Entities;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaBookingSystem.ViewModels.Admin.Movies
{
    public class MovieListViewModel
    {
        // Filter values (kept in the form after submit)
        public string? SearchTerm { get; set; }

        public bool? IsActive { get; set; }

        public int? GenreId { get; set; }

        public string SortOrder { get; set; } = "title_asc";

        // Options for the genre filter
        public List<SelectListItem> GenreOptions { get; set; } = new();

        // True when any filter is active (used for Clear button and empty state)
        public bool HasFilters =>
            !string.IsNullOrWhiteSpace(SearchTerm)
            || IsActive.HasValue
            || GenreId.HasValue;

        public List<Movie> Movies { get; set; } = new();
    }
}