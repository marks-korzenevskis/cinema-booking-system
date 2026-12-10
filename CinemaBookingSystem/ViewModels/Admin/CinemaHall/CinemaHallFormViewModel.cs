using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.ViewModels.Admin.CinemaHall
{
    public class CinemaHallFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hall name is required.")]
        [StringLength(100, ErrorMessage = "Hall name cannot exceed 100 characters.")]
        [Display(Name = "Hall Name")]
        public string Name { get; set; } = string.Empty;
    }
}
