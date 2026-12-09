using System.ComponentModel.DataAnnotations;
using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.Seats
{
    public class SeatFormViewModel
    {
        public int Id { get; set; }

        public int CinemaHallId { get; set; }

        [Required(ErrorMessage = "Row number is required.")]
        [RegularExpression(
            @"^(A|B|C|D|E|F|G|H|I|J)$",
            ErrorMessage = "Row must be between A and J."
        )]
        [Display(Name = "Row")]
        public string RowNumber { get; set; } = string.Empty;

        [Required]
        [Range(1, 12, ErrorMessage = "Seat number must be between 1 and 12.")]
        [Display(Name = "Seat Number")]
        public int SeatNumber { get; set; }

        [Display(Name = "Seat Type")]
        public SeatType SeatType { get; set; } = SeatType.Standard;
    }
}
