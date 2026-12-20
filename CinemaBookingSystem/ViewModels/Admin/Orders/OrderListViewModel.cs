namespace CinemaBookingSystem.ViewModels.Admin.Orders
{
    public class OrderListViewModel
    {
        // Filter values (kept in the form after submit)
        public string? SearchTerm { get; set; }

        public List<OrderListItemViewModel> Orders { get; set; } = new();
    }
}