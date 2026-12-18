using CinemaBookingSystem.Models.Entities;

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
        public List<DashboardOrderViewModel> RecentOrders { get; set; } = new();
        public List<DashboardScreeningViewModel> UpcomingScreeningsList { get; set; } = new();
        public List<DashboardTopMovieViewModel> TopMovies { get; set; } = new();
    }
    public class DashboardOrderViewModel
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }   // Riga time
        public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; }
    }
    public class DashboardScreeningViewModel
    {
        public string MovieTitle { get; set; } = string.Empty;
        public string HallName { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }   // Riga time
        public int SoldSeats { get; set; }
        public int TotalSeats { get; set; }
        public int OccupancyPercent =>
            TotalSeats == 0 ? 0 : SoldSeats * 100 / TotalSeats;
    }
    public class DashboardTopMovieViewModel
    {
        public string Title { get; set; } = string.Empty;
        public int TicketsSold { get; set; }
        public decimal Revenue { get; set; }
    }
}