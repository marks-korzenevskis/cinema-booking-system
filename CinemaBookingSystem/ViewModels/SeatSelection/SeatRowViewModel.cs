namespace CinemaBookingSystem.ViewModels.SeatSelection
{
    public class SeatRowViewModel
    {
        public string RowNumber { get; set; } = string.Empty;

        public List<SeatViewModel> Seats { get; set; } = new();
    }
}