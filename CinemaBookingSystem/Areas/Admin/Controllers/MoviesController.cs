using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Admin.Movies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class MoviesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MoviesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var movies = await _context.Movies
                .Include(m => m.Genres)
                .OrderBy(m => m.Title)
                .ToListAsync();

            return View(movies);
        }
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new MovieViewModel
            {
                AvailableGenres = await GetAvailableGenresAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MovieViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableGenres = await GetAvailableGenresAsync();
                return View(model);
            }

            var selectedGenres = await _context.Genres
                .Where(g => model.SelectedGenreIds.Contains(g.Id))
                .ToListAsync();

            var movie = new Movie
            {
                Title = model.Title,
                Description = model.Description,
                DurationMinutes = model.DurationMinutes,
                ReleaseDate = model.ReleaseDate,
                PosterUrl = model.PosterUrl,
                AgeRating = model.AgeRating,
                Genres = selectedGenres
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Movie created successfully!";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _context.Movies
                .Include(m => m.Screenings)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            if (movie.Screenings.Any())
            {
                TempData["ErrorMessage"] =
                    "This movie cannot be deleted because it has associated screenings. Deactivate it instead.";

                return RedirectToAction(nameof(Index));
            }

            _context.Movies.Remove(movie);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Movie deleted successfully!";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _context.Movies
                .Include(m => m.Genres)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            var model = new MovieViewModel
            {
                Id = movie.Id,
                Title = movie.Title,
                Description = movie.Description,
                DurationMinutes = movie.DurationMinutes,
                ReleaseDate = movie.ReleaseDate,
                PosterUrl = movie.PosterUrl,
                AgeRating = movie.AgeRating,

                SelectedGenreIds = movie.Genres
                    .Select(g => g.Id)
                    .ToList(),

                AvailableGenres = await GetAvailableGenresAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(MovieViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.AvailableGenres = await GetAvailableGenresAsync();
                return View(model);
            }

            var movie = await _context.Movies
                .Include(m => m.Genres)
                .FirstOrDefaultAsync(m => m.Id == model.Id);

            if (movie == null)
            {
                return NotFound();
            }

            var selectedGenres = await _context.Genres
                .Where(g => model.SelectedGenreIds.Contains(g.Id))
                .ToListAsync();

            movie.Title = model.Title;
            movie.Description = model.Description;
            movie.DurationMinutes = model.DurationMinutes;
            movie.ReleaseDate = model.ReleaseDate;
            movie.PosterUrl = model.PosterUrl;
            movie.AgeRating = model.AgeRating;
            movie.Genres = selectedGenres;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Movie updated successfully!";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _context.Movies
                .Include(m => m.Genres)
                .Include(m => m.Screenings
                    .Where(s => s.IsActive && s.StartTime > DateTime.UtcNow))
                .ThenInclude(s => s.CinemaHall)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            var rigaTimeZone = GetRigaTimeZone();

            foreach (var screening in movie.Screenings)
            {
                screening.StartTime = ConvertUtcToRigaTime(
                    screening.StartTime, rigaTimeZone);

                screening.EndTime = ConvertUtcToRigaTime(
                    screening.EndTime, rigaTimeZone);
            }

            return View(movie);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var movie = await _context.Movies.FindAsync(id);

            if (movie == null)
            {
                return NotFound();
            }

            movie.IsActive = !movie.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = movie.IsActive
                ? "Movie activated successfully!"
                : "Movie deactivated successfully!";

            return RedirectToAction(nameof(Index));
        }
        private async Task<List<SelectListItem>> GetAvailableGenresAsync()
        {
            return await _context.Genres
                .OrderBy(g => g.Name)
                .Select(g => new SelectListItem
                {
                    Value = g.Id.ToString(),
                    Text = g.Name
                })
                .ToListAsync();
        }
        private static DateTime ConvertUtcToRigaTime(
            DateTime utcTime,
            TimeZoneInfo timeZone)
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