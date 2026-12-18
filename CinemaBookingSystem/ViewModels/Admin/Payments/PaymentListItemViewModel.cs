using CinemaBookingSystem.Models.Entities;

namespace CinemaBookingSystem.ViewModels.Admin.Payments
{
    public class PaymentListItemViewModel
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public decimal Amount { get; set; }

        public PaymentMethod Method { get; set; }

        public PaymentStatus Status { get; set; }

        public string? TransactionReference { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}