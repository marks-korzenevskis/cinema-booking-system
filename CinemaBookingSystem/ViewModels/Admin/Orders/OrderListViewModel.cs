using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.Orders
{
    public class OrderListViewModel
    {
        // Filter values (kept in the form after submit)
        public string? SearchTerm { get; set; }

        public OrderStatus? Status { get; set; }

        // True when any filter is active (used for Clear button and empty state)
        public bool HasFilters =>
            !string.IsNullOrWhiteSpace(SearchTerm) || Status.HasValue;

        public List<OrderListItemViewModel> Orders { get; set; } = new();
    }
}