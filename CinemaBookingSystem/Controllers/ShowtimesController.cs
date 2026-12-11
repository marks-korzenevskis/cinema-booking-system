using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Showtimes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Controllers
{
    public class ShowtimesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShowtimesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(DateOnly? date)
        {
            var now = DateTime.UtcNow;

            // Get all available screening dates
            var availableDates = await _context.Screenings
                .Where(s => s.IsActive && s.StartTime > DateTime.UtcNow)
                .Select(s => DateOnly.FromDateTime(s.StartTime))
                .Distinct()
                .OrderBy(d => d)
                .ToListAsync();

            // Select the requested date or the nearest available date
            var selectedDate = date.HasValue &&
                               availableDates.Contains(date.Value)
                ? date.Value
                : availableDates.FirstOrDefault();

            // Get screenings for the selected date
            var screenings = await _context.Screenings
                .Where(s =>
                    s.IsActive &&
                    s.StartTime > DateTime.UtcNow &&
                    DateOnly.FromDateTime(s.StartTime) == selectedDate)
                .OrderBy(s => s.StartTime)
                .Select(s => new ScreeningCardViewModel
                {
                    ScreeningId = s.Id,
                    MovieTitle = s.Movie.Title,
                    PosterUrl = s.Movie.PosterUrl,
                    ReleaseYear = s.Movie.ReleaseDate.Year,
                    AgeRating = s.Movie.AgeRating,
                    DurationMinutes = s.Movie.DurationMinutes,
                    Genres = s.Movie.Genres
                        .Select(g => g.Name)
                        .ToList(),
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    CinemaHallName = s.CinemaHall.Name,
                    StandardPrice = s.StandardPrice,
                    VipPrice = s.VipPrice,
                    TotalSeats = s.CinemaHall.Seats
                        .Count(seat => seat.IsActive),

                    AvailableSeats = s.CinemaHall.Seats
                        .Count(seat =>
                            seat.IsActive &&

                            // No active orders
                            !_context.OrderItems.Any(oi =>
                                oi.ScreeningId == s.Id &&
                                oi.SeatId == seat.Id &&
                                (oi.Order.Status == OrderStatus.Pending ||
                                 oi.Order.Status == OrderStatus.Paid)) &&

                            // No active seat holds
                            !_context.SeatHolds.Any(sh =>
                                sh.ScreeningId == s.Id &&
                                sh.SeatId == seat.Id &&
                                sh.ExpiresAt > now)
                        )
                })
                .ToListAsync();

            var viewModel = new ShowtimesViewModel
            {
                AvailableDates = availableDates,
                SelectedDate = selectedDate,
                Screenings = screenings
            };

            return View(viewModel);
        }
    }
}
