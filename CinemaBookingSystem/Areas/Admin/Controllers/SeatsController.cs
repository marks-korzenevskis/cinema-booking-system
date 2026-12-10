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
        [HttpGet]
        public async Task<IActionResult> Generate(int hallId)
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
                TempData["ErrorMessage"] =
                    "This cinema hall has reached the maximum capacity of 120 seats.";

                return RedirectToAction(
                    nameof(Manage),
                    new { hallId = hall.Id }
                );
            }

            var model = new GenerateSeatsViewModel
            {
                CinemaHallId = hall.Id
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(GenerateSeatsViewModel model)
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

            if (hall.Seats.Count >= 120)
            {
                TempData["ErrorMessage"] =
                    "This cinema hall has reached the maximum capacity of 120 seats.";

                return RedirectToAction(
                    nameof(Manage),
                    new { hallId = hall.Id }
                );
            }

            var existingSeats = hall.Seats
                .Select(s => $"{s.RowNumber}{s.SeatNumber}")
                .ToHashSet();

            for (int row = 0; row < model.NumberOfRows; row++)
            {
                string rowNumber = ((char)('A' + row)).ToString();

                for (int seatNumber = 1; seatNumber <= model.SeatsPerRow; seatNumber++)
                {
                    string seatKey = $"{rowNumber}{seatNumber}";

                    if (existingSeats.Contains(seatKey))
                    {
                        model.SkippedSeats++;
                        continue;
                    }

                    model.SeatsToCreate.Add(seatKey);
                }
            }

            int availableCapacity = 120 - hall.Seats.Count;

            if (model.SeatsToCreate.Count > availableCapacity)
            {
                ModelState.AddModelError(
                    string.Empty,
                    $"Cannot generate {model.SeatsToCreate.Count} seats. " +
                    $"Only {availableCapacity} seats can still be added to this hall."
                );

                return View(model);
            }

            return View("Preview", model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Confirm(GenerateSeatsViewModel model)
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
                return View("Generate", model);
            }

            if (hall.Seats.Count >= 120)
            {
                TempData["ErrorMessage"] =
                    "This cinema hall has reached the maximum capacity of 120 seats.";

                return RedirectToAction(
                    nameof(Manage),
                    new { hallId = hall.Id }
                );
            }

            var existingSeats = hall.Seats
                .Select(s => $"{s.RowNumber}{s.SeatNumber}")
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var seatsToCreate = new List<Seat>();
            int skippedSeats = 0;

            for (int row = 0; row < model.NumberOfRows; row++)
            {
                string rowNumber = ((char)('A' + row)).ToString();

                for (int seatNumber = 1; seatNumber <= model.SeatsPerRow; seatNumber++)
                {
                    string seatKey = $"{rowNumber}{seatNumber}";

                    if (existingSeats.Contains(seatKey))
                    {
                        skippedSeats++;
                        continue;
                    }

                    seatsToCreate.Add(new Seat
                    {
                        CinemaHallId = hall.Id,
                        RowNumber = rowNumber,
                        SeatNumber = seatNumber,
                        SeatType = SeatType.Standard
                    });
                }
            }

            int availableCapacity = 120 - hall.Seats.Count;

            if (seatsToCreate.Count > availableCapacity)
            {
                TempData["ErrorMessage"] =
                    $"Cannot generate {seatsToCreate.Count} seats. " +
                    $"Only {availableCapacity} seats can still be added.";

                return RedirectToAction(
                    nameof(Manage),
                    new { hallId = hall.Id }
                );
            }

            if (seatsToCreate.Count == 0)
            {
                TempData["ErrorMessage"] =
                    "No new seats were generated. All requested seats already exist.";

                return RedirectToAction(
                    nameof(Manage),
                    new { hallId = hall.Id }
                );
            }

            _context.Seats.AddRange(seatsToCreate);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Successfully generated {seatsToCreate.Count} seats. {skippedSeats} existing seats were skipped.";

            return RedirectToAction(
                nameof(Manage),
                new { hallId = hall.Id }
            );
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var seat = await _context.Seats.FirstOrDefaultAsync(s => s.Id == id);

            if (seat == null)
                return NotFound();

            var model = new SeatFormViewModel
            {
                CinemaHallId = seat.CinemaHallId,
                RowNumber = seat.RowNumber,
                SeatNumber = seat.SeatNumber,
                SeatType = seat.SeatType
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SeatFormViewModel model)
        {
            var seat = await _context.Seats.FindAsync(model.Id);

            if (seat == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View(model);

            var rowNumber = model.RowNumber.Trim().ToUpperInvariant();

            var hallSeats = await _context.Seats
                .Where(s => s.CinemaHallId == seat.CinemaHallId && s.Id != seat.Id)
                .ToListAsync();

            bool rowExists = hallSeats.Any(s => s.RowNumber == rowNumber);

            if (!rowExists && hallSeats.Select(s => s.RowNumber).Distinct().Count() >= 10)
            {
                ModelState.AddModelError(
                    nameof(model.RowNumber),
                    "A cinema hall cannot have more than 10 rows.");
            }

            int seatsInRow = hallSeats.Count(s => s.RowNumber == rowNumber);

            if (seatsInRow >= 12)
            {
                ModelState.AddModelError(
                    nameof(model.SeatNumber),
                    "A row cannot contain more than 12 seats.");
            }

            bool seatExists = hallSeats.Any(s =>
                s.RowNumber == rowNumber &&
                s.SeatNumber == model.SeatNumber);

            if (seatExists)
            {
                ModelState.AddModelError(
                    nameof(model.SeatNumber),
                    "This seat already exists in the selected row.");
            }

            if (!ModelState.IsValid)
                return View(model);

            seat.RowNumber = rowNumber;
            seat.SeatNumber = model.SeatNumber;
            seat.SeatType = model.SeatType;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Seat updated successfully.";

            return RedirectToAction(nameof(Manage), new { hallId = seat.CinemaHallId });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var seat = await _context.Seats
                .Include(s => s.OrderItems)
                .Include(s => s.SeatHolds)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (seat == null)
                return NotFound();

            int hallId = seat.CinemaHallId;

            if (seat.OrderItems.Any() || seat.SeatHolds.Any())
            {
                TempData["ErrorMessage"] =
                    "This seat cannot be deleted because it has order history or seat holds.";

                return RedirectToAction(nameof(Manage), new { hallId });
            }

            _context.Seats.Remove(seat);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Seat deleted successfully.";

            return RedirectToAction(nameof(Manage), new { hallId });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var seat = await _context.Seats.FindAsync(id);

            if (seat == null)
                return NotFound();

            seat.IsActive = !seat.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = seat.IsActive
                ? "Seat activated successfully."
                : "Seat deactivated successfully.";

            return RedirectToAction(nameof(Manage), new { hallId = seat.CinemaHallId });
        }
    }
}
