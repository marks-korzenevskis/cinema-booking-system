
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
            var rigaTimeZone = GetRigaTimeZone();

            var rigaNow = ConvertUtcToRigaTime(now, rigaTimeZone);
            var today = DateOnly.FromDateTime(rigaNow);

            // Get all upcoming screening dates in Riga time
            var screeningStartTimes = await _context.Screenings
                .Where(s => s.IsActive && s.StartTime > now)
                .Select(s => s.StartTime)
                .ToListAsync();

            var availableDates = screeningStartTimes
                .Select(startTime =>
                    DateOnly.FromDateTime(
                        ConvertUtcToRigaTime(startTime, rigaTimeZone)))
                .Distinct()
                .OrderBy(d => d)
                .ToList();

            if (!availableDates.Any())
            {
                return View(new ShowtimesViewModel
                {
                    SelectedDate = today
                });
            }

            // Select the requested date or the nearest available date
            var selectedDate = date.HasValue &&
                               availableDates.Contains(date.Value)
                ? date.Value
                : availableDates.First();

            // Convert selected Riga date boundaries to UTC
            var rigaDayStart = selectedDate.ToDateTime(TimeOnly.MinValue);
            var rigaDayEnd = selectedDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var utcDayStart = TimeZoneInfo.ConvertTimeToUtc(
                rigaDayStart, rigaTimeZone);

            var utcDayEnd = TimeZoneInfo.ConvertTimeToUtc(
                rigaDayEnd, rigaTimeZone);

            // Get screenings for the selected Riga date
            var screenings = await _context.Screenings
                .Where(s =>
                    s.IsActive &&
                    s.StartTime > now &&
                    s.StartTime >= utcDayStart &&
                    s.StartTime < utcDayEnd)
                .OrderBy(s => s.StartTime)
                .Select(s => new ScreeningCardViewModel
                {
                    MovieId = s.MovieId,
                    ScreeningId = s.Id,
                    MovieTitle = s.Movie.Title,
                    PosterUrl = s.Movie.PosterUrl,
                    ReleaseYear = s.Movie.ReleaseDate.Year,
                    AgeRating = s.Movie.AgeRating,
                    DurationMinutes = s.Movie.DurationMinutes,
                    Genres = s.Movie.Genres
                        .Select(g => g.Name)
                        .ToList(),

                    StartTime = ConvertUtcToRigaTime(
                        s.StartTime, rigaTimeZone),
                    EndTime = ConvertUtcToRigaTime(
                        s.EndTime, rigaTimeZone),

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
