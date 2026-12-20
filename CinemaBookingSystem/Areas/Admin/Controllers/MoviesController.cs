using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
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

        public async Task<IActionResult> Index(
            string? searchTerm,
            bool? isActive,
            int? genreId,
            string sortOrder = "title_asc")
        {
            var query = _context.Movies
                .AsNoTracking()
                .Include(m => m.Genres)
                .AsQueryable();

            // Search by title
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(m =>
                    EF.Functions.ILike(m.Title, $"%{searchTerm.Trim()}%"));
            }

            // Filter by status
            if (isActive.HasValue)
            {
                query = query.Where(m => m.IsActive == isActive.Value);
            }

            // Filter by genre
            if (genreId.HasValue)
            {
                query = query.Where(m => m.Genres.Any(g => g.Id == genreId.Value));
            }

            // Sorting (Id is the tie-breaker so the order is always stable)
            query = sortOrder switch
            {
                "title_desc" => query.OrderByDescending(m => m.Title).ThenBy(m => m.Id),
                "release_desc" => query.OrderByDescending(m => m.ReleaseDate).ThenBy(m => m.Id),
                "release_asc" => query.OrderBy(m => m.ReleaseDate).ThenBy(m => m.Id),
                "added_desc" => query.OrderByDescending(m => m.Id),
                _ => query.OrderBy(m => m.Title).ThenBy(m => m.Id)
            };

            var viewModel = new MovieListViewModel
            {
                SearchTerm = searchTerm,
                IsActive = isActive,
                GenreId = genreId,
                SortOrder = sortOrder,
                GenreOptions = await GetAvailableGenresAsync(),
                Movies = await query.ToListAsync()
            };

            return View(viewModel);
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
            var now = DateTime.UtcNow;

            var movie = await _context.Movies
                .AsNoTracking()
                .Where(m => m.Id == id)
                .Select(m => new
                {
                    m.Id,
                    m.Title,
                    m.Description,
                    m.DurationMinutes,
                    m.ReleaseDate,
                    m.PosterUrl,
                    m.AgeRating,
                    m.IsActive,
                    Genres = m.Genres.Select(g => g.Name).ToList(),
                    Screenings = m.Screenings
                        .Where(s => s.IsActive && s.StartTime > now)
                        .OrderBy(s => s.StartTime)
                        .Select(s => new
                        {
                            HallName = s.CinemaHall.Name,
                            s.StartTime,
                            s.EndTime,
                            s.StandardPrice,
                            s.VipPrice,
                            SoldSeats = s.OrderItems.Count(oi => oi.Order.Status == OrderStatus.Paid),
                            TotalSeats = s.CinemaHall.Seats.Count(seat => seat.IsActive)
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (movie == null)
            {
                return NotFound();
            }

            var viewModel = new MovieDetailsViewModel
            {
                Id = movie.Id,
                Title = movie.Title,
                Description = movie.Description,
                DurationMinutes = movie.DurationMinutes,
                ReleaseDate = movie.ReleaseDate,
                PosterUrl = movie.PosterUrl,
                AgeRating = movie.AgeRating,
                IsActive = movie.IsActive,
                Genres = movie.Genres,
                Screenings = movie.Screenings
                    .Select(s => new MovieDetailsScreeningViewModel
                    {
                        HallName = s.HallName,
                        StartTime = RigaTime.FromUtc(s.StartTime),
                        EndTime = RigaTime.FromUtc(s.EndTime),
                        StandardPrice = s.StandardPrice,
                        VipPrice = s.VipPrice,
                        SoldSeats = s.SoldSeats,
                        TotalSeats = s.TotalSeats
                    })
                    .ToList()
            };

            return View(viewModel);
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
    }
}