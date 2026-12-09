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
    }
}
