namespace CinemaBookingSystem.ViewModels.Admin.Dashboard
{
    public class DashboardViewModel
    {
        public int TotalMovies { get; set; }
        public int UpcomingScreenings { get; set; }
        public int PaidOrders { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalUsers { get; set; }
        public List<string> RevenueLabels { get; set; } = new();
        public List<decimal> RevenueValues { get; set; } = new();
    }
}