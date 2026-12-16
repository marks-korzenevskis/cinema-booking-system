using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Services
{
    public class SeatHoldService
    {
        private const int HoldMinutes = 10;
        private const int MaxSeatsPerScreening = 10;

        private readonly ApplicationDbContext _context;

        public SeatHoldService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<SeatHoldResult> HoldSeatsAsync(
            string userId,
            int screeningId,
            IReadOnlyCollection<int> seatIds)
        {
            var requestedSeatIds = seatIds.Distinct().ToList();

            if (requestedSeatIds.Count == 0 ||
                requestedSeatIds.Count > MaxSeatsPerScreening)
            {
                return SeatHoldResult.Fail(
                    $"Please select between 1 and {MaxSeatsPerScreening} seats.");
            }

            var now = DateTime.UtcNow;

            var screening = await _context.Screenings
                .AsNoTracking()
                .FirstOrDefaultAsync(s =>
                    s.Id == screeningId &&
                    s.IsActive &&
                    s.StartTime > now);

            if (screening == null)
            {
                return SeatHoldResult.Fail("This screening is not available.");
            }

            // All seats must exist, be active and belong to the screening's hall.
            var validSeatCount = await _context.Seats
                .CountAsync(s =>
                    requestedSeatIds.Contains(s.Id) &&
                    s.CinemaHallId == screening.CinemaHallId &&
                    s.IsActive);

            if (validSeatCount != requestedSeatIds.Count)
            {
                return SeatHoldResult.Fail("One or more seats are invalid.");
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Seats already sold (or in an unpaid order).
                var isBooked = await _context.OrderItems
                    .AnyAsync(oi =>
                        oi.ScreeningId == screeningId &&
                        requestedSeatIds.Contains(oi.SeatId) &&
                        (oi.Order.Status == OrderStatus.Pending ||
                         oi.Order.Status == OrderStatus.Paid));

                if (isBooked)
                {
                    return SeatHoldResult.Fail(
                        "One or more seats are no longer available.");
                }

                var existingHolds = await _context.SeatHolds
                    .Where(sh =>
                        sh.ScreeningId == screeningId &&
                        requestedSeatIds.Contains(sh.SeatId))
                    .ToListAsync();

                // Someone else holds a seat and the hold is still active.
                if (existingHolds.Any(sh =>
                        sh.UserId != userId && sh.ExpiresAt > now))
                {
                    return SeatHoldResult.Fail(
                        "One or more seats are being held by another customer.");
                }

                // The unique index (ScreeningId, SeatId) ignores expiry,
                // so expired holds must be deleted before inserting new ones.
                var expiredHolds = existingHolds
                    .Where(sh => sh.ExpiresAt <= now)
                    .ToList();

                _context.SeatHolds.RemoveRange(expiredHolds);

                var alreadyHeldByUser = existingHolds
                    .Except(expiredHolds)
                    .Select(sh => sh.SeatId)
                    .ToHashSet();

                var expiresAt = now.AddMinutes(HoldMinutes);

                var seatIdsToHold = requestedSeatIds
                    .Where(id => !alreadyHeldByUser.Contains(id))
                    .ToList();

                var activeHoldCount = await _context.SeatHolds
                    .CountAsync(sh =>
                        sh.UserId == userId &&
                        sh.ScreeningId == screeningId &&
                        sh.ExpiresAt > now);

                if (activeHoldCount + seatIdsToHold.Count > MaxSeatsPerScreening)
                {
                    return SeatHoldResult.Fail(
                        $"You can hold up to {MaxSeatsPerScreening} seats per screening.");
                }

                foreach (var seatId in seatIdsToHold)
                {
                    _context.SeatHolds.Add(new SeatHold
                    {
                        UserId = userId,
                        ScreeningId = screeningId,
                        SeatId = seatId,
                        CreatedAt = now,
                        ExpiresAt = expiresAt
                    });
                }

                await _context.SaveChangesAsync();

                // One shared deadline for the whole cart.
                await _context.SeatHolds
                    .Where(sh => sh.UserId == userId && sh.ExpiresAt > now)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(sh => sh.ExpiresAt, expiresAt));

                await transaction.CommitAsync();

                return SeatHoldResult.Ok();
            }
            catch (DbUpdateException)
            {
                // Unique index violation: another user took the seat
                // between our check and the insert.
                return SeatHoldResult.Fail(
                    "One or more seats are no longer available.");
            }
        }
    }
}