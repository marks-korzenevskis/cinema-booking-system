using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Cart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CinemaBookingSystem.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly SeatHoldService _seatHoldService;

        public CartController(ApplicationDbContext context, SeatHoldService seatHoldService)
        {
            _context = context;
            _seatHoldService = seatHoldService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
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

            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int screeningId, List<int>? seatIds)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var result = await _seatHoldService.HoldSeatsAsync(
                userId,
                screeningId,
                seatIds ?? new List<int>());

            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Error;

                return RedirectToAction(
                    "Index", "SeatSelection", new { screeningId });
            }

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // Only the owner's hold can be deleted.
            var deletedCount = await _context.SeatHolds
                .Where(sh => sh.Id == id && sh.UserId == userId)
                .ExecuteDeleteAsync();

            if (deletedCount == 0)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Seat removed from your cart.";

            return RedirectToAction(nameof(Index));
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