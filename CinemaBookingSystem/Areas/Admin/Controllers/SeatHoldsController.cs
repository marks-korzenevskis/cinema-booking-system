using CinemaBookingSystem.Data;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Admin.SeatHolds;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SeatHoldsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SeatHoldsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTime.UtcNow;

            var holds = await _context.SeatHolds
                .AsNoTracking()
                .OrderByDescending(sh => sh.ExpiresAt)
                .Select(sh => new SeatHoldListItemViewModel
                {
                    Id = sh.Id,
                    CustomerName =
                        sh.User.FirstName + " " + sh.User.LastName,
                    MovieTitle = sh.Screening.Movie.Title,
                    ScreeningStart = sh.Screening.StartTime,
                    SeatLabel = sh.Seat.RowNumber + sh.Seat.SeatNumber.ToString(),
                    SeatType = sh.Seat.SeatType,
                    ExpiresAt = sh.ExpiresAt,
                    IsExpired = sh.ExpiresAt <= now
                })
                .ToListAsync();

            foreach (var hold in holds)
            {
                hold.ScreeningStart = RigaTime.FromUtc(hold.ScreeningStart);
                hold.ExpiresAt = RigaTime.FromUtc(hold.ExpiresAt);
            }

            return View(holds);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Release(int id)
        {
            var deletedCount = await _context.SeatHolds
                .Where(sh => sh.Id == id)
                .ExecuteDeleteAsync();

            if (deletedCount == 0)
            {
                TempData["ErrorMessage"] = "The seat hold no longer exists.";
            }
            else
            {
                TempData["SuccessMessage"] = "Seat hold released.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CleanExpired()
        {
            var now = DateTime.UtcNow;

            var deletedCount = await _context.SeatHolds
                .Where(sh => sh.ExpiresAt <= now)
                .ExecuteDeleteAsync();

            TempData["SuccessMessage"] =
                $"Deleted {deletedCount} expired seat holds.";

            return RedirectToAction(nameof(Index));
        }
    }
}