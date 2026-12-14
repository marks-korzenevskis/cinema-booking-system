using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.SeatSelection
{
    public class SeatViewModel
    {
        public int Id { get; set; }

        public int SeatNumber { get; set; }

        public SeatType SeatType { get; set; }

        public SeatStatus Status { get; set; }

        public int RowNumber { get; set; }
    }

    public enum SeatStatus
    {
        Available,
        Booked,
        Held,
        HeldByCurrentUser
    }
}