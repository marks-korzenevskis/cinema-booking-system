using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Cart;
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
        public async Task<CartViewModel> GetCartAsync(string userId)
        {
            var now = DateTime.UtcNow;

            // The cart is the list of the user's active seat holds.
            var holds = await _context.SeatHolds
                .AsNoTracking()
                .Where(sh =>
                    sh.UserId == userId &&
                    sh.ExpiresAt > now &&
                    sh.Screening.IsActive &&
                    sh.Screening.StartTime > now)
                .OrderBy(sh => sh.Screening.StartTime)
                .ThenBy(sh => sh.Seat.RowNumber)
                .ThenBy(sh => sh.Seat.SeatNumber)
                .Select(sh => new
                {
                    HoldId = sh.Id,
                    sh.ScreeningId,
                    MovieTitle = sh.Screening.Movie.Title,
                    sh.Screening.Movie.PosterUrl,
                    CinemaHallName = sh.Screening.CinemaHall.Name,
                    sh.Screening.StartTime,
                    sh.Screening.EndTime,
                    sh.Seat.RowNumber,
                    sh.Seat.SeatNumber,
                    sh.Seat.SeatType,
                    Price = sh.Seat.SeatType == SeatType.VIP
                        ? sh.Screening.VipPrice
                        : sh.Screening.StandardPrice,
                    sh.ExpiresAt
                })
                .ToListAsync();

            var rigaTimeZone = GetRigaTimeZone();

            var viewModel = new CartViewModel
            {
                Groups = holds
                    .GroupBy(h => h.ScreeningId)
                    .Select(g =>
                    {
                        var first = g.First();

                        return new CartGroupViewModel
                        {
                            ScreeningId = first.ScreeningId,
                            MovieTitle = first.MovieTitle,
                            PosterUrl = first.PosterUrl,
                            CinemaHallName = first.CinemaHallName,
                            StartTime = ConvertUtcToRigaTime(
                                first.StartTime, rigaTimeZone),
                            EndTime = ConvertUtcToRigaTime(
                                first.EndTime, rigaTimeZone),
                            Items = g.Select(h => new CartItemViewModel
                            {
                                HoldId = h.HoldId,
                                SeatLabel = $"{h.RowNumber}{h.SeatNumber}",
                                SeatType = h.SeatType,
                                Price = h.Price
                            }).ToList()
                        };
                    })
                    .ToList()
            };

            if (holds.Any())
            {
                var expiresAtUtc = holds.Min(h => h.ExpiresAt);

                viewModel.ExpiresAtUtc = DateTime.SpecifyKind(
                    expiresAtUtc, DateTimeKind.Utc);

                viewModel.HeldUntil = ConvertUtcToRigaTime(
                    expiresAtUtc, rigaTimeZone);
            }

            return viewModel;
        }

        private static DateTime ConvertUtcToRigaTime(
            DateTime utcTime, TimeZoneInfo timeZone)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.SpecifyKind(utcTime, DateTimeKind.Utc),
                timeZone);
        }

        private static TimeZoneInfo GetRigaTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("Europe/Riga");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time");
            }
        }
    }
}