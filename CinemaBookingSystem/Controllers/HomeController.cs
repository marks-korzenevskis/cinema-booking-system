
using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models;
using CinemaBookingSystem.Services;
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
            var upcoming = await _context.Screenings
                .AsNoTracking()
                .Where(s => s.IsActive && s.StartTime > now)
                .OrderBy(s => s.StartTime)
                .Take(3)
                .Select(s => new
                {
                    s.Id,
                    MovieTitle = s.Movie.Title,
                    s.Movie.PosterUrl,
                    s.StartTime,
                    CinemaHallName = s.CinemaHall.Name,
                    s.StandardPrice
                })
                .ToListAsync();

            var upcomingScreenings = upcoming
                .Select(s => new UpcomingScreeningViewModel
                {
                    Id = s.Id,
                    MovieTitle = s.MovieTitle,
                    PosterUrl = s.PosterUrl,
                    StartTime = RigaTime.FromUtc(s.StartTime),
                    CinemaHallName = s.CinemaHallName,
                    StandardPrice = s.StandardPrice
                })
                .ToList();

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
