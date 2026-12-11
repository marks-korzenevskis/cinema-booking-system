using CinemaBookingSystem.Data;
using CinemaBookingSystem.ViewModels.MoviesCatalog;
using Microsoft.AspNetCore.Mvc;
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
        public async Task<IActionResult> Index(string? searchTerm)
        {
            var query = _context.Movies
                .Where(m => m.IsActive);

            // Search by movie title
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query = query.Where(m =>
                    EF.Functions.ILike(m.Title, $"%{searchTerm}%"));
            }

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

            var viewModel = new MovieCatalogViewModel
            {
                Movies = movies,
                SearchTerm = searchTerm
            };

            return View(viewModel);
        }
    }
}