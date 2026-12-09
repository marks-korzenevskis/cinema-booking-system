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
                    TotalScreenings = h.Screenings.Count()
                })
                .FirstOrDefaultAsync();

            if (hall == null)
            {
                return NotFound();
            }

            return View(hall);
        }
    }
}
