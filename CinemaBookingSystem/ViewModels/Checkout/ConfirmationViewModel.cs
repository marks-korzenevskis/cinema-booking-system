using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Checkout
{
    public class ConfirmationViewModel
    {
        public int OrderId { get; set; }

        public DateTime OrderDate { get; set; }

        public OrderStatus Status { get; set; }

        public decimal TotalAmount { get; set; }

        public string? TransactionReference { get; set; }

        public List<ConfirmationScreeningViewModel> Screenings { get; set; } = new();

        public bool CanCancel { get; set; }
    }
}