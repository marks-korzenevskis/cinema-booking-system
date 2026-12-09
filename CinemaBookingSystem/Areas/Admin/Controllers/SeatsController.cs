using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Admin.Seats;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SeatsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SeatsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Manage(int hallId)
        {
            var hall = await _context.CinemaHalls
                .Where(h => h.Id == hallId)
                .Select(h => new ManageSeatsViewModel
                {
                    CinemaHallId = h.Id,
                    CinemaHallName = h.Name,
                    IsHallActive = h.IsActive,

                    TotalSeats = h.Seats.Count(),

                    StandardSeats = h.Seats.Count(s =>
                        s.SeatType == SeatType.Standard),

                    VipSeats = h.Seats.Count(s =>
                        s.SeatType == SeatType.VIP),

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
        [HttpGet]
        public async Task<IActionResult> Create(int hallId)
        {
            var hall = await _context.CinemaHalls
                .Include(h => h.Seats)
                .FirstOrDefaultAsync(h => h.Id == hallId);

            if (hall == null)
            {
                return NotFound();
            }

            if (hall.Seats.Count >= 120)
            {
                TempData["ErrorMessage"] = "This cinema hall has reached the maximum capacity of 120 seats.";

                return RedirectToAction(
                    nameof(Manage),
                    new { hallId = hall.Id }
                );
            }

            var model = new SeatFormViewModel
            {
                CinemaHallId = hall.Id
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SeatFormViewModel model)
        {
            var hall = await _context.CinemaHalls
                .Include(h => h.Seats)
                .FirstOrDefaultAsync(h => h.Id == model.CinemaHallId);

            if (hall == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var rowNumber = model.RowNumber.Trim().ToUpperInvariant();

            if (hall.Seats.Count >= 120)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "A cinema hall cannot have more than 120 seats."
                );

                return View(model);
            }

            // Maximum 10 rows per hall
            bool rowExists = hall.Seats.Any(s => s.RowNumber == rowNumber);

            if (!rowExists && hall.Seats.Select(s => s.RowNumber).Distinct().Count() >= 10)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "A cinema hall cannot have more than 10 rows."
                );

                return View(model);
            }

            // Maximum 12 seats per row
            int seatsInRow = hall.Seats.Count(s => s.RowNumber == rowNumber);

            if (seatsInRow >= 12)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "A row cannot contain more than 12 seats."
                );

                return View(model);
            }

            // Check for duplicate seat number
            bool seatExists = hall.Seats.Any(s =>
                s.RowNumber == rowNumber &&
                s.SeatNumber == model.SeatNumber);

            if (seatExists)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "This seat already exists in the selected row."
                );

                return View(model);
            }

            var seat = new Seat
            {
                CinemaHallId = hall.Id,
                RowNumber = rowNumber,
                SeatNumber = model.SeatNumber,
                SeatType = model.SeatType
            };

            _context.Seats.Add(seat);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Seat created successfully.";

            return RedirectToAction(
                nameof(Manage),
                new { hallId = hall.Id }
            );
        }
    }
}
