using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.ViewModels.Admin.Genres
{
    public class GenreViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Genre name is required.")]
        [MaxLength(50, ErrorMessage = "Genre name cannot exceed 50 characters.")]
        [Display(Name = "Genre Name")]
        public string Name { get; set; } = string.Empty;
    }
}