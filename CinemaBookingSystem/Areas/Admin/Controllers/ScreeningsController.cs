using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Admin.Screenings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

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

        public async Task<IActionResult> Index(
            string? searchTerm,
            int? hallId,
            bool? isActive,
            DateOnly? dateFrom,
            DateOnly? dateTo,
            string sortOrder = "start_asc")
        {
            var query = _context.Screenings.AsNoTracking();

            // Search by movie title
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(s =>
                    EF.Functions.ILike(s.Movie.Title, $"%{searchTerm.Trim()}%"));
            }

            // Filter by cinema hall
            if (hallId.HasValue)
            {
                query = query.Where(s => s.CinemaHallId == hallId.Value);
            }

            // Filter by status
            if (isActive.HasValue)
            {
                query = query.Where(s => s.IsActive == isActive.Value);
            }

            // Filter by date range (dates are Riga days, StartTime is stored in UTC)
            if (dateFrom.HasValue)
            {
                var fromUtc = RigaTime.ToUtc(dateFrom.Value.ToDateTime(TimeOnly.MinValue));
                query = query.Where(s => s.StartTime >= fromUtc);
            }

            if (dateTo.HasValue)
            {
                var toUtc = RigaTime.ToUtc(dateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
                query = query.Where(s => s.StartTime < toUtc);
            }

            // Sorting (Id is the tie-breaker so the order is always stable)
            query = sortOrder switch
            {
                "start_desc" => query.OrderByDescending(s => s.StartTime).ThenBy(s => s.Id),
                "movie_asc" => query.OrderBy(s => s.Movie.Title).ThenBy(s => s.StartTime),
                "price_asc" => query.OrderBy(s => s.StandardPrice).ThenBy(s => s.Id),
                "price_desc" => query.OrderByDescending(s => s.StandardPrice).ThenBy(s => s.Id),
                _ => query.OrderBy(s => s.StartTime).ThenBy(s => s.Id)
            };

            var screenings = await query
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

            var viewModel = new ScreeningListViewModel
            {
                SearchTerm = searchTerm,
                HallId = hallId,
                IsActive = isActive,
                DateFrom = dateFrom,
                DateTo = dateTo,
                SortOrder = sortOrder,
                HallOptions = await _context.CinemaHalls
                    .AsNoTracking()
                    .OrderBy(h => h.Name)
                    .Select(h => new SelectListItem
                    {
                        Value = h.Id.ToString(),
                        Text = h.Name
                    })
                    .ToListAsync(),
                        Screenings = screenings
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var viewModel = new ScreeningFormViewModel();

            await PopulateDropdownsAsync(viewModel);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ScreeningFormViewModel viewModel)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(viewModel);
                return View(viewModel);
            }

            var movie = await _context.Movies
                .FirstOrDefaultAsync(m =>
                    m.Id == viewModel.MovieId && m.IsActive);

            if (movie == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.MovieId),
                    "Selected movie does not exist or is inactive.");
            }

            var hall = await _context.CinemaHalls
                .FirstOrDefaultAsync(h =>
                    h.Id == viewModel.CinemaHallId && h.IsActive);

            if (hall == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.CinemaHallId),
                    "Selected cinema hall does not exist or is inactive.");
            }

            if (movie == null || hall == null)
            {
                await PopulateDropdownsAsync(viewModel);
                return View(viewModel);
            }

            // Convert the selected Riga local time to UTC.
            var rigaTimeZone = GetRigaTimeZone();

            var localStartTime = DateTime.SpecifyKind(
                viewModel.StartTime,
                DateTimeKind.Unspecified);

            if (localStartTime == default)
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "Please select a valid start time.");
            }
            else if (rigaTimeZone.IsInvalidTime(localStartTime))
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "The selected time does not exist due to the daylight saving time change.");
            }
            else if (rigaTimeZone.IsAmbiguousTime(localStartTime))
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "The selected time is ambiguous due to the daylight saving time change.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(viewModel);
                return View(viewModel);
            }

            var startTimeUtc = TimeZoneInfo.ConvertTimeToUtc(
                localStartTime,
                rigaTimeZone);

            if (startTimeUtc <= DateTime.UtcNow)
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "Screening start time must be in the future.");

                await PopulateDropdownsAsync(viewModel);
                return View(viewModel);
            }
            var endTimeUtc = startTimeUtc.AddMinutes(movie.DurationMinutes);

            // Add the 15-minute buffer for scheduling conflict checks.
            var bufferedEndTimeUtc = endTimeUtc.AddMinutes(15);

            var hasConflict = await _context.Screenings
                .AnyAsync(s =>
                    s.CinemaHallId == hall.Id &&
                    s.IsActive &&
                    s.StartTime < bufferedEndTimeUtc &&
                    s.EndTime.AddMinutes(15) > startTimeUtc);

            if (hasConflict)
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "The selected cinema hall is already occupied during this time. " +
                    "There must be at least 15 minutes between screenings.");

                await PopulateDropdownsAsync(viewModel);
                return View(viewModel);
            }

            var screening = new Screening
            {
                MovieId = movie.Id,
                CinemaHallId = hall.Id,
                StartTime = startTimeUtc,
                EndTime = endTimeUtc,
                StandardPrice = viewModel.StandardPrice,
                VipPrice = viewModel.VipPrice,
                IsActive = true
            };

            _context.Screenings.Add(screening);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Screening created successfully.";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var screening = await _context.Screenings
                .AsNoTracking()
                .Where(s => s.Id == id)
                .Select(s => new ScreeningListItemViewModel
                {
                    Id = s.Id,
                    MovieTitle = s.Movie.Title,
                    CinemaHallName = s.CinemaHall.Name,
                    StartTime = s.StartTime,
                    EndTime = s.EndTime,
                    StandardPrice = s.StandardPrice,
                    VipPrice = s.VipPrice,
                    IsActive = s.IsActive,
                    SoldSeats = s.OrderItems.Count(oi => oi.Order.Status == OrderStatus.Paid),
                    TotalSeats = s.CinemaHall.Seats.Count(seat => seat.IsActive)
                })
                .FirstOrDefaultAsync();

            if (screening == null)
            {
                return NotFound();
            }

            var rigaTimeZone = GetRigaTimeZone();

            screening.StartTime = ConvertUtcToRigaTime(
                screening.StartTime, rigaTimeZone);

            screening.EndTime = ConvertUtcToRigaTime(
                screening.EndTime, rigaTimeZone);

            return View(screening);
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var screening = await _context.Screenings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);

            if (screening == null)
            {
                return NotFound();
            }

            var rigaTimeZone = GetRigaTimeZone();

            var viewModel = new ScreeningFormViewModel
            {
                Id = screening.Id,
                MovieId = screening.MovieId,
                CinemaHallId = screening.CinemaHallId,
                StartTime = ConvertUtcToRigaTime(
                    screening.StartTime, rigaTimeZone),
                StandardPrice = screening.StandardPrice,
                VipPrice = screening.VipPrice
            };

            await PopulateDropdownsAsync(
                viewModel,
                screening.MovieId,
                screening.CinemaHallId);

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            ScreeningFormViewModel viewModel)
        {
            if (id != viewModel.Id)
            {
                return BadRequest();
            }

            var screening = await _context.Screenings
                .FirstOrDefaultAsync(s => s.Id == id);

            if (screening == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(
                    viewModel,
                    screening.MovieId,
                    screening.CinemaHallId);

                return View(viewModel);
            }

            var movie = await _context.Movies
                .FirstOrDefaultAsync(m =>
                    m.Id == viewModel.MovieId &&
                    (m.IsActive || m.Id == screening.MovieId));

            if (movie == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.MovieId),
                    "Selected movie does not exist or is inactive.");
            }

            var hall = await _context.CinemaHalls
                .FirstOrDefaultAsync(h =>
                    h.Id == viewModel.CinemaHallId &&
                    (h.IsActive || h.Id == screening.CinemaHallId));

            if (hall == null)
            {
                ModelState.AddModelError(
                    nameof(viewModel.CinemaHallId),
                    "Selected cinema hall does not exist or is inactive.");
            }

            if (movie == null || hall == null)
            {
                await PopulateDropdownsAsync(
                    viewModel,
                    screening.MovieId,
                    screening.CinemaHallId);

                return View(viewModel);
            }

            var rigaTimeZone = GetRigaTimeZone();

            var localStartTime = DateTime.SpecifyKind(
                viewModel.StartTime,
                DateTimeKind.Unspecified);

            if (localStartTime == default)
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "Please select a valid start time.");
            }
            else if (rigaTimeZone.IsInvalidTime(localStartTime))
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "The selected time does not exist due to the daylight saving time change.");
            }
            else if (rigaTimeZone.IsAmbiguousTime(localStartTime))
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "The selected time is ambiguous due to the daylight saving time change.");
            }

            if (!ModelState.IsValid)
            {
                await PopulateDropdownsAsync(
                    viewModel,
                    screening.MovieId,
                    screening.CinemaHallId);

                return View(viewModel);
            }

            var startTimeUtc = TimeZoneInfo.ConvertTimeToUtc(
                localStartTime,
                rigaTimeZone);

            if (startTimeUtc <= DateTime.UtcNow)
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "Screening start time must be in the future.");

                await PopulateDropdownsAsync(
                    viewModel,
                    screening.MovieId,
                    screening.CinemaHallId);

                return View(viewModel);
            }

            var endTimeUtc = startTimeUtc.AddMinutes(
                movie.DurationMinutes);

            var bufferedEndTimeUtc = endTimeUtc.AddMinutes(15);

            var hasConflict = await _context.Screenings
                .AnyAsync(s =>
                    s.Id != screening.Id &&
                    s.CinemaHallId == hall.Id &&
                    s.IsActive &&
                    s.StartTime < bufferedEndTimeUtc &&
                    s.EndTime.AddMinutes(15) > startTimeUtc);

            if (hasConflict)
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartTime),
                    "The selected cinema hall is already occupied during this time. There must be at least 15 minutes between screenings.");

                await PopulateDropdownsAsync(
                    viewModel,
                    screening.MovieId,
                    screening.CinemaHallId);

                return View(viewModel);
            }

            screening.MovieId = movie.Id;
            screening.CinemaHallId = hall.Id;
            screening.StartTime = startTimeUtc;
            screening.EndTime = endTimeUtc;
            screening.StandardPrice = viewModel.StandardPrice;
            screening.VipPrice = viewModel.VipPrice;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Screening updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var screening = await _context.Screenings
                .Include(s => s.OrderItems)
                .Include(s => s.SeatHolds)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (screening == null)
            {
                return NotFound();
            }

            if (screening.OrderItems.Any() || screening.SeatHolds.Any())
            {
                TempData["ErrorMessage"] =
                    "This screening cannot be deleted because it has associated orders or seat holds.";

                return RedirectToAction(nameof(Index));
            }

            _context.Screenings.Remove(screening);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Screening deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var screening = await _context.Screenings.FirstOrDefaultAsync(s => s.Id == id);

            if (screening == null)
            {
                return NotFound();
            }

            if (screening.IsActive)
            {
                screening.IsActive = false;
            }
            else
            {
                if (screening.StartTime <= DateTime.UtcNow)
                {
                    TempData["ErrorMessage"] =
                        "A screening that has already started cannot be activated.";

                    return RedirectToAction(nameof(Index));
                }

                screening.IsActive = true;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = screening.IsActive
                ? "Screening activated successfully."
                : "Screening deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdownsAsync(
            ScreeningFormViewModel viewModel,
            int? currentMovieId = null,
            int? currentCinemaHallId = null)
        {
            viewModel.AvailableMovies = await _context.Movies
                .AsNoTracking()
                .Where(m => m.IsActive || m.Id == currentMovieId)
                .OrderBy(m => m.Title)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = m.Title
                })
                .ToListAsync();

            viewModel.AvailableCinemaHalls = await _context.CinemaHalls
                .AsNoTracking()
                .Where(h => h.IsActive || h.Id == currentCinemaHallId)
                .OrderBy(h => h.Name)
                .Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = h.Name
                })
                .ToListAsync();

            viewModel.MovieDurations = await _context.Movies
                .AsNoTracking()
                .Where(m => m.IsActive || m.Id == currentMovieId)
                .ToDictionaryAsync(m => m.Id, m => m.DurationMinutes);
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
