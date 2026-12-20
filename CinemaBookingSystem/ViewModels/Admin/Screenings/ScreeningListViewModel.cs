using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaBookingSystem.ViewModels.Admin.Screenings
{
    public class ScreeningListViewModel
    {
        // Filter values (kept in the form after submit)
        public string? SearchTerm { get; set; }

        public int? HallId { get; set; }

        public bool? IsActive { get; set; }

        public DateOnly? DateFrom { get; set; }

        public DateOnly? DateTo { get; set; }

        public string SortOrder { get; set; } = "start_asc";

        // Options for the cinema hall filter
        public List<SelectListItem> HallOptions { get; set; } = new();

        // True when any filter is active (used for Clear button and empty state)
        public bool HasFilters =>
            !string.IsNullOrWhiteSpace(SearchTerm)
            || HallId.HasValue
            || IsActive.HasValue
            || DateFrom.HasValue
            || DateTo.HasValue;

        public List<ScreeningListItemViewModel> Screenings { get; set; } = new();
    }
}