using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.SeatSelection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CinemaBookingSystem.Controllers
{
    public class SeatSelectionController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SeatSelectionController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int screeningId)
        {
            var now = DateTime.UtcNow;
            var rigaTimeZone = GetRigaTimeZone();

            var screening = await _context.Screenings
                .AsNoTracking()
                .Where(s =>
                    s.Id == screeningId &&
                    s.IsActive &&
                    s.StartTime > now)
                .Select(s => new
                {
                    s.Id,
                    MovieTitle = s.Movie.Title,
                    PosterUrl = s.Movie.PosterUrl,
                    CinemaHallName = s.CinemaHall.Name,
                    s.StartTime,
                    s.EndTime,
                    s.StandardPrice,
                    s.VipPrice,
                    s.CinemaHallId
                })
                .FirstOrDefaultAsync();

            if (screening == null)
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var seats = await _context.Seats
                .AsNoTracking()
                .Where(s =>
                    s.CinemaHallId == screening.CinemaHallId &&
                    s.IsActive)
                .OrderBy(s => s.RowNumber)
                .ThenBy(s => s.SeatNumber)
                .Select(s => new SeatViewModel
                {
                    Id = s.Id,
                    SeatNumber = s.SeatNumber,
                    SeatType = s.SeatType,
                    RowNumber = s.RowNumber,

                    Status = _context.OrderItems.Any(oi =>
                        oi.ScreeningId == screeningId &&
                        oi.SeatId == s.Id &&
                        (oi.Order.Status == OrderStatus.Pending ||
                         oi.Order.Status == OrderStatus.Paid))
                            ? SeatStatus.Booked
                            : _context.SeatHolds.Any(sh =>
                                sh.ScreeningId == screeningId &&
                                sh.SeatId == s.Id &&
                                sh.ExpiresAt > now &&
                                sh.UserId == userId)
                                    ? SeatStatus.HeldByCurrentUser
                                    : _context.SeatHolds.Any(sh =>
                                        sh.ScreeningId == screeningId &&
                                        sh.SeatId == s.Id &&
                                        sh.ExpiresAt > now)
                                            ? SeatStatus.Held
                                            : SeatStatus.Available
                     }).ToListAsync();

            var seatRows = seats
                .GroupBy(s => s.RowNumber)
                .OrderBy(g => g.Key)
                .Select(g => new SeatRowViewModel
                {
                    RowNumber = g.Key,
                    Seats = g.OrderBy(s => s.SeatNumber).ToList()
                })
                .ToList();

            var viewModel = new SeatSelectionViewModel
            {
                ScreeningId = screening.Id,
                MovieTitle = screening.MovieTitle,
                PosterUrl = screening.PosterUrl,
                CinemaHallName = screening.CinemaHallName,

                StartTime = ConvertUtcToRigaTime(
                screening.StartTime, rigaTimeZone),

                EndTime = ConvertUtcToRigaTime(
                screening.EndTime, rigaTimeZone),

                StandardPrice = screening.StandardPrice,
                VipPrice = screening.VipPrice,

                Rows = seatRows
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