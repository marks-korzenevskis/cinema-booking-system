using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Admin.CinemaHall;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CinemaHallsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CinemaHallsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var halls = await _context.CinemaHalls
                .Select(h => new CinemaHallListItemViewModel
                {
                    Id = h.Id,
                    Name = h.Name,
                    IsActive = h.IsActive,

                    TotalSeats = h.Seats.Count(),

                    StandardSeats = h.Seats.Count(s =>
                        s.SeatType == SeatType.Standard),

                    VipSeats = h.Seats.Count(s =>
                        s.SeatType == SeatType.VIP)
                })
                .OrderBy(h => h.Name)
                .ToListAsync();

            return View(halls);
        }
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CinemaHallFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var hall = new CinemaHall
            {
                Name = model.Name
            };

            _context.CinemaHalls.Add(hall);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cinema hall created successfully.";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hall = await _context.CinemaHalls.FindAsync(id);

            if (hall == null)
            {
                return NotFound();
            }

            var model = new CinemaHallFormViewModel
            {
                Id = hall.Id,
                Name = hall.Name
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CinemaHallFormViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var hall = await _context.CinemaHalls.FindAsync(model.Id);

            if (hall == null)
            {
                return NotFound();
            }

            hall.Name = model.Name;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cinema hall updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var hall = await _context.CinemaHalls
                .Where(h => h.Id == id)
                .Select(h => new CinemaHallDetailsViewModel
                {
                    Id = h.Id,
                    Name = h.Name,
                    IsActive = h.IsActive,
                    TotalSeats = h.Seats.Count(),
                    StandardSeats = h.Seats.Count(s =>
                        s.SeatType == SeatType.Standard),
                    VipSeats = h.Seats.Count(s =>
                        s.SeatType == SeatType.VIP),
                    TotalScreenings = h.Screenings.Count(s =>
                        s.IsActive && s.StartTime > DateTime.UtcNow),
                    Seats = h.Seats
                        .OrderBy(s => s.RowNumber)
                        .ThenBy(s => s.SeatNumber)
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (hall == null)
            {
                return NotFound();
            }

            return View(hall);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hall = await _context.CinemaHalls
                .Include(h => h.Seats)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hall == null)
            {
                return NotFound();
            }

            bool hasScreenings = await _context.Screenings
                .AnyAsync(s => s.CinemaHallId == id);

            bool hasBookedSeats = hall.Seats
                .Any(s => s.OrderItems.Any());

            if (hasScreenings || hasBookedSeats)
            {
                TempData["ErrorMessage"] =
                    "This cinema hall cannot be deleted because it has associated screenings or seats used in order history.";

                return RedirectToAction(nameof(Index));
            }

            _context.CinemaHalls.Remove(hall);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cinema hall deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var hall = await _context.CinemaHalls.FindAsync(id);

            if (hall == null)
            {
                return NotFound();
            }

            hall.IsActive = !hall.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = hall.IsActive
                ? "Cinema hall activated successfully."
                : "Cinema hall deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
