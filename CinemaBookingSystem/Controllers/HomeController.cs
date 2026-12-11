
using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models;
using CinemaBookingSystem.ViewModels.Home;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CinemaBookingSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTime.UtcNow;

            // Get 3 random active movies
            var featuredMovies = await _context.Movies
                .AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => EF.Functions.Random())
                .Take(3)
                .Select(m => new FeaturedMovieViewModel
                {
                    Id = m.Id,
                    Title = m.Title,
                    PosterUrl = m.PosterUrl,
                    GenreNames = m.Genres
                        .Select(g => g.Name)
                        .ToList(),
                    HasUpcomingScreenings = m.Screenings
                        .Any(s => s.IsActive && s.StartTime > now)
                })
                .ToListAsync();

            // Get 3 nearest active screenings
            var upcomingScreenings = await _context.Screenings
                .AsNoTracking()
                .Where(s => s.IsActive && s.StartTime > now)
                .OrderBy(s => s.StartTime)
                .Take(3)
                .Select(s => new UpcomingScreeningViewModel
                {
                    Id = s.Id,
                    MovieTitle = s.Movie.Title,
                    PosterUrl = s.Movie.PosterUrl,
                    StartTime = s.StartTime,
                    CinemaHallName = s.CinemaHall.Name,
                    StandardPrice = s.StandardPrice
                })
                .ToListAsync();

            var viewModel = new HomeViewModel
            {
                FeaturedMovies = featuredMovies,
                UpcomingScreenings = upcomingScreenings
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
