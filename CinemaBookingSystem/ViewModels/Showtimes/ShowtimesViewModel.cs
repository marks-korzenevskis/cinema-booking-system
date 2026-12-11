namespace CinemaBookingSystem.ViewModels.Showtimes
{
    public class ShowtimesViewModel
    {
        public List<DateOnly> AvailableDates { get; set; } = new();

        public DateOnly SelectedDate { get; set; }

        public List<ScreeningCardViewModel> Screenings { get; set; } = new();
    }
}
