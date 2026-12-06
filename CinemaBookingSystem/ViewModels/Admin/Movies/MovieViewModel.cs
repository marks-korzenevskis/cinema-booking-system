using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CinemaBookingSystem.ViewModels.Admin.Movies
{
    public class MovieViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Movie title is required.")]
        [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters.")]
        [Display(Name = "Movie Title")]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
        public string? Description { get; set; }

        [Required]
        [Range(1, 600, ErrorMessage = "Duration must be between 1 and 600 minutes.")]
        [Display(Name = "Duration (minutes)")]
        public int DurationMinutes { get; set; }

        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Release Date")]
        public DateOnly ReleaseDate { get; set; }

        [MaxLength(500, ErrorMessage = "Poster URL cannot exceed 500 characters.")]
        [Display(Name = "Poster URL")]
        public string? PosterUrl { get; set; }

        [Required(ErrorMessage = "Age rating is required.")]
        [MaxLength(10, ErrorMessage = "Age rating cannot exceed 10 characters.")]
        [Display(Name = "Age Rating")]
        public string AgeRating { get; set; } = string.Empty;

        [Display(Name = "Genres")]
        public List<int> SelectedGenreIds { get; set; } = new();

        public IEnumerable<SelectListItem> AvailableGenres { get; set; }
            = Enumerable.Empty<SelectListItem>();
    }
}