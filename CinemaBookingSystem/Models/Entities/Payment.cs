using System.ComponentModel.DataAnnotations;

namespace CinemaBookingSystem.Models.Entities
{
    public class Payment
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public decimal Amount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? ProcessedAt { get; set; }

        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        public PaymentMethod PaymentMethod { get; set; }

        [MaxLength(100)]
        public string? TransactionReference { get; set; }

        public Order Order { get; set; } = null!;
    }
}
