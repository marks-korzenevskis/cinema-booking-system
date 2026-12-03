using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.Models.Entities
{
    public class CinemaHall
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public ICollection<Seat> Seats { get; set; } = new List<Seat>();
        public ICollection<Screening> Screenings { get; set; }
            = new List<Screening>();
    }
}
