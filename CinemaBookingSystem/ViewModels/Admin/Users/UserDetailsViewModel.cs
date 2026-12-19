using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.Users
{
    public class UserDetailsViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsDeactivated { get; set; }
        public bool IsCurrentUser { get; set; }
        public List<UserOrderViewModel> Orders { get; set; } = new();
    }

    public class UserOrderViewModel
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }   // Riga time
        public decimal TotalAmount { get; set; }
        public OrderStatus Status { get; set; }
    }
}