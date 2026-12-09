using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.ViewModels.Admin.Seats
{
    public class GenerateSeatsViewModel
    {
        public int CinemaHallId { get; set; }

        [Required]
        [Range(1, 10, ErrorMessage = "Number of rows must be between 1 and 10.")]
        [Display(Name = "Number of Rows")]
        public int NumberOfRows { get; set; } = 1;

        [Required]
        [Range(1, 12, ErrorMessage = "Seats per row must be between 1 and 12.")]
        [Display(Name = "Seats per Row")]
        public int SeatsPerRow { get; set; } = 1;

        public List<string> SeatsToCreate { get; set; } = new();

        public int SkippedSeats { get; set; }
    }
}