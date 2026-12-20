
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

            // Active movies that have upcoming screenings, soonest first
            var nowShowing = await _context.Movies
                .AsNoTracking()
                .Where(m => m.IsActive &&
                            m.Screenings.Any(s => s.IsActive && s.StartTime > now))
                .OrderBy(m => m.Screenings
                    .Where(s => s.IsActive && s.StartTime > now)
                    .Min(s => s.StartTime))
                .Take(4)
                .Select(m => new
                {
                    m.Id,
                    m.Title,
                    m.PosterUrl,
                    GenreNames = m.Genres.Select(g => g.Name).ToList(),
                    NextScreening = m.Screenings
                        .Where(s => s.IsActive && s.StartTime > now)
                        .Min(s => s.StartTime)
                })
                .ToListAsync();

            var nowShowingMovies = nowShowing
                .Select(m => new NowShowingMovieViewModel
                {
                    Id = m.Id,
                    Title = m.Title,
                    PosterUrl = m.PosterUrl,
                    GenreNames = m.GenreNames,
                    NextScreeningTime = RigaTime.FromUtc(m.NextScreening)
                })
                .ToList();

            var viewModel = new HomeViewModel
            {
                NowShowingMovies = nowShowingMovies,
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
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
