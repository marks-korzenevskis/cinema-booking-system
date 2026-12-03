using Microsoft.AspNetCore.Identity;

namespace CinemaBookingSystem.Models.Entities
{
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public ICollection<Order> Orders { get; set; }
            = new List<Order>();
        public ICollection<SeatHold> SeatHolds { get; set; }
            = new List<SeatHold>();
    }
}
