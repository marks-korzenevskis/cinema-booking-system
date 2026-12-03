using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.Models.Entities
{
    public class Movie
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        [Range(1, 600)]
        public int DurationMinutes { get; set; }

        public DateOnly ReleaseDate { get; set; }

        [MaxLength(500)]
        public string? PosterUrl { get; set; }

        [Required]
        [MaxLength(10)]
        public string AgeRating { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public ICollection<Genre> Genres { get; set; } = new List<Genre>();
        public ICollection<Screening> Screenings { get; set; }
            = new List<Screening>();
    }
}
