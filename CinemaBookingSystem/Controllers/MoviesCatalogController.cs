using CinemaBookingSystem.Data;
using CinemaBookingSystem.ViewModels.MoviesCatalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Controllers
{
    public class MoviesCatalogController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MoviesCatalogController(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index(
            string? searchTerm,
            List<int>? selectedGenreIds,
            List<string>? selectedAgeRatings,
            int? releaseYearFrom,
            int? releaseYearTo,
            string screeningAvailability = "all",
            string sortBy = "title",
            bool sortDescending = false)
        {
            var query = _context.Movies
                .Where(m => m.IsActive);

            // Search by movie title
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(m =>
                    EF.Functions.ILike(m.Title, $"%{searchTerm}%"));
            }

            // Filter by selected genres
            if (selectedGenreIds != null && selectedGenreIds.Any())
            {
                query = query.Where(m =>
                    m.Genres.Any(g => selectedGenreIds.Contains(g.Id)));
            }

            // Filter by selected age ratings
            if (selectedAgeRatings != null && selectedAgeRatings.Any())
            {
                query = query.Where(m =>
                    selectedAgeRatings.Contains(m.AgeRating));
            }

            // Filter by selected release years
            if (releaseYearFrom.HasValue)
            {
                query = query.Where(m =>
                    m.ReleaseDate.Year >= releaseYearFrom.Value);
            }

            if (releaseYearTo.HasValue)
            {
                query = query.Where(m =>
                    m.ReleaseDate.Year <= releaseYearTo.Value);
            }

            // Filter by screening availability
            if (screeningAvailability == "with")
            {
                query = query.Where(m =>
                    m.Screenings.Any(s =>
                        s.IsActive && s.StartTime > DateTime.UtcNow));
            }
            else if (screeningAvailability == "without")
            {
                query = query.Where(m =>
                    !m.Screenings.Any(s =>
                        s.IsActive && s.StartTime > DateTime.UtcNow));
            }

            // Sorting
            query = (sortBy, sortDescending) switch
            {
                ("title", false) => query.OrderBy(m => m.Title),
                ("title", true) => query.OrderByDescending(m => m.Title),

                ("releaseDate", false) => query.OrderBy(m => m.ReleaseDate),
                ("releaseDate", true) => query.OrderByDescending(m => m.ReleaseDate),

                _ => query.OrderBy(m => m.Title)
            };

            var movies = await query
                .Select(m => new MovieCatalogItemViewModel
                {
                    Id = m.Id,
                    Title = m.Title,
                    ReleaseDate = m.ReleaseDate,
                    AgeRating = m.AgeRating,
                    PosterUrl = m.PosterUrl,

                    GenreNames = m.Genres
                        .Select(g => g.Name)
                        .ToList(),

                    HasUpcomingScreenings = m.Screenings
                        .Any(s => s.IsActive && s.StartTime > DateTime.UtcNow)
                })
                .ToListAsync();

            var genreOptions = await _context.Genres
                .OrderBy(g => g.Name)
                .Select(g => new SelectListItem
                {
                    Value = g.Id.ToString(),
                    Text = g.Name,
                    Selected = selectedGenreIds != null &&
                               selectedGenreIds.Contains(g.Id)
                })
                .ToListAsync();

            var ageRatingOptions = await _context.Movies
                .Where(m => m.IsActive)
                .Select(m => m.AgeRating)
                .Distinct()
                .OrderBy(r => r)
                .Select(r => new SelectListItem
                {
                    Value = r,
                    Text = r,
                    Selected = selectedAgeRatings != null &&
                               selectedAgeRatings.Contains(r)
                })
                .ToListAsync();

            var availableReleaseYears = await _context.Movies
                .Where(m => m.IsActive)
                .Select(m => m.ReleaseDate.Year)
                .Distinct()
                .OrderByDescending(y => y)
                .Select(y => new SelectListItem
                {
                    Value = y.ToString(),
                    Text = y.ToString()
                })
                .ToListAsync();

            var viewModel = new MovieCatalogViewModel
            {
                Movies = movies,
                SearchTerm = searchTerm,

                SelectedGenreIds = selectedGenreIds ?? new List<int>(),
                GenreOptions = genreOptions,

                SelectedAgeRatings = selectedAgeRatings ?? new List<string>(),
                AgeRatingOptions = ageRatingOptions,

                ReleaseYearFrom = releaseYearFrom,
                ReleaseYearTo = releaseYearTo,
                AvailableReleaseYears = availableReleaseYears,

                ScreeningAvailability = screeningAvailability,

                SortBy = sortBy,
                SortDescending = sortDescending,
            };

            return View(viewModel);
        }
    }
}