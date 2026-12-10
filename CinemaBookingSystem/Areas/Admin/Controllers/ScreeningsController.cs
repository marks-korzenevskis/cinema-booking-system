using CinemaBookingSystem.Data;
using CinemaBookingSystem.ViewModels.Admin.Screenings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ScreeningsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ScreeningsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var screenings = await _context.Screenings
                .AsNoTracking()
                .OrderBy(s => s.StartTime)
                .Select(s => new ScreeningListItemViewModel
                {
                    Id = s.Id,
                    MovieTitle = s.Movie.Title,
                    CinemaHallName = s.CinemaHall.Name,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    StandardPrice = s.StandardPrice,
                    VipPrice = s.VipPrice,
                    IsActive = s.IsActive
                })
                .ToListAsync();

            var rigaTimeZone = GetRigaTimeZone();

            foreach (var screening in screenings)
            {
                screening.StartTime = ConvertUtcToRigaTime(
                    screening.StartTime, rigaTimeZone);

                screening.EndTime = ConvertUtcToRigaTime(
                    screening.EndTime, rigaTimeZone);
            }

            return View(screenings);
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
