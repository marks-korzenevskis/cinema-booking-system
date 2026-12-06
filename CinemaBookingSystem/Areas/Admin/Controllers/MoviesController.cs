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
    }
}