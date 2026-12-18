using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.SeatHolds
{
    public class SeatHoldListItemViewModel
    {
        public int Id { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public string MovieTitle { get; set; } = string.Empty;

        public DateTime ScreeningStart { get; set; }

        public string SeatLabel { get; set; } = string.Empty;

        public SeatType SeatType { get; set; }

        public DateTime ExpiresAt { get; set; }

        public bool IsExpired { get; set; }
    }
}