namespace CinemaBookingSystem.ViewModels.Admin.Users
{
    public class UserListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<string> Roles { get; set; } = new();
        public int OrdersCount { get; set; }
        public bool IsDeactivated { get; set; }
        public bool IsCurrentUser { get; set; }
    }
}