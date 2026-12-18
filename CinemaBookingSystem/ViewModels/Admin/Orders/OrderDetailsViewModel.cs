using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Checkout;

namespace CinemaBookingSystem.ViewModels.Admin.Orders
{
    public class OrderDetailsViewModel
    {
        public ConfirmationViewModel Order { get; set; } = null!;

        public string CustomerId { get; set; } = string.Empty;

        public string CustomerName { get; set; } = string.Empty;

        public string CustomerEmail { get; set; } = string.Empty;

        public OrderPaymentViewModel? Payment { get; set; }
    }

    public class OrderPaymentViewModel
    {
        public decimal Amount { get; set; }

        public PaymentStatus Status { get; set; }

        public PaymentMethod Method { get; set; }

        public string? TransactionReference { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? ProcessedAt { get; set; }
    }
}