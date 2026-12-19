using CinemaBookingSystem.Data;
using CinemaBookingSystem.Services;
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

            var viewModel = await _seatHoldService.GetCartAsync(userId);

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
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveScreening(int screeningId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // Only the owner's holds for this screening are deleted.
            var deletedCount = await _context.SeatHolds
                .Where(sh => sh.ScreeningId == screeningId && sh.UserId == userId)
                .ExecuteDeleteAsync();

            if (deletedCount == 0)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = deletedCount == 1
                ? "Seat removed from your cart."
                : $"{deletedCount} seats removed from your cart.";

            return RedirectToAction(nameof(Index));
        }
    }
}