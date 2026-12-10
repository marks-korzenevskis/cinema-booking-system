using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaBookingSystem.ViewModels.Admin.Screenings
{
    public class ScreeningFormViewModel
    {
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a movie.")]
        [Display(Name = "Movie")]
        public int MovieId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select a cinema hall.")]
        [Display(Name = "Cinema Hall")]
        public int CinemaHallId { get; set; }

        [Required(ErrorMessage = "Start time is required.")]
        [Display(Name = "Start Time")]
        public DateTime StartTime { get; set; }

        [Required]
        [Range(0.01, 1000,
            ErrorMessage = "Standard price must be between 0.01 and 1000.")]
        [Display(Name = "Standard Price (€)")]
        public decimal StandardPrice { get; set; }

        [Required]
        [Range(0.01, 1000,
            ErrorMessage = "VIP price must be between 0.01 and 1000.")]
        [Display(Name = "VIP Price (€)")]
        public decimal VipPrice { get; set; }

        public Dictionary<int, int> MovieDurations { get; set; } = new();

        public List<SelectListItem> AvailableMovies { get; set; } = new();

        public List<SelectListItem> AvailableCinemaHalls { get; set; } = new();
    }
}