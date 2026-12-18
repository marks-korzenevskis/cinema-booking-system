using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Checkout;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Services
{
    public class CheckoutService
    {
        private readonly ApplicationDbContext _context;

        public CheckoutService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<CheckoutResult> PlaceOrderAsync(
            string userId,
            bool simulateSuccess,
            decimal expectedTotal)
        {
            var now = DateTime.UtcNow;

            // 1. The user's active holds are the cart.
            var holds = await _context.SeatHolds
                .Include(sh => sh.Seat)
                .Include(sh => sh.Screening)
                .Where(sh =>
                    sh.UserId == userId &&
                    sh.ExpiresAt > now &&
                    sh.Screening.IsActive &&
                    sh.Screening.StartTime > now)
                .ToListAsync();

            if (holds.Count == 0)
            {
                return CheckoutResult.Fail(
                    "Your cart is empty or your seats have expired.");
            }

            // 2. Prices are calculated on the server from the database.
            var items = holds
                .Select(h => new OrderItem
                {
                    ScreeningId = h.ScreeningId,
                    SeatId = h.SeatId,
                    Price = h.Seat.SeatType == SeatType.VIP
                        ? h.Screening.VipPrice
                        : h.Screening.StandardPrice,
                    // Only a paid order keeps the seats sold.
                    IsActive = simulateSuccess
                })
                .ToList();

            var total = items.Sum(i => i.Price);

            if (total != expectedTotal)
            {
                return CheckoutResult.Fail(
                    "Prices have changed. Please review your cart again.");
            }

            // 3. Check again that none of the seats has been sold.
            foreach (var screeningHolds in holds.GroupBy(h => h.ScreeningId))
            {
                var screeningId = screeningHolds.Key;
                var seatIds = screeningHolds.Select(h => h.SeatId).ToList();

                var alreadySold = await _context.OrderItems
                    .AnyAsync(oi =>
                        oi.IsActive &&
                        oi.ScreeningId == screeningId &&
                        seatIds.Contains(oi.SeatId));

                if (alreadySold)
                {
                    return CheckoutResult.Fail(
                        "One or more seats are no longer available.");
                }
            }

            // 4. Build the order. The payment is simulated, so its
            //    result is known and the final statuses are set at once.
            var order = new Order
            {
                UserId = userId,
                OrderDate = now,
                TotalAmount = total,
                Status = simulateSuccess
                    ? OrderStatus.Paid
                    : OrderStatus.Failed,
                OrderItems = items
            };

            order.Payments.Add(new Payment
            {
                Amount = total,
                CreatedAt = now,
                ProcessedAt = DateTime.UtcNow,
                Status = simulateSuccess
                    ? PaymentStatus.Succeeded
                    : PaymentStatus.Failed,
                PaymentMethod = PaymentMethod.Card,
                TransactionReference = simulateSuccess
                    ? $"TEST-{Guid.NewGuid():N}"
                    : null
            });

            _context.Orders.Add(order);

            // The seats are sold, so the holds are no longer needed.
            // After a failed payment the holds stay, so the user can retry.
            if (simulateSuccess)
            {
                _context.SeatHolds.RemoveRange(holds);
            }

            try
            {
                // One SaveChanges is one database transaction:
                // order, items, payment and hold removal succeed together
                // or not at all.
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // The partial unique index on OrderItems was violated:
                // another order has just taken one of the seats.
                return CheckoutResult.Fail(
                    "One or more seats are no longer available. " +
                    "Please review your cart.");
            }

            return simulateSuccess
                ? CheckoutResult.Ok(order.Id)
                : CheckoutResult.Fail(
                    "Payment failed. Your seats are still held, " +
                    "you can try again.");
        }
    }
}