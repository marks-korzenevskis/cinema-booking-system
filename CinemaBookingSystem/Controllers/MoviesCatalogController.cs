using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.MovieCatalog;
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
            string sortOrder = "title_asc",
            int page = 1)
        {
            var query = _context.Movies
                .Where(m => m.IsActive);

            var totalCatalogMovies = await query.CountAsync();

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
            query = sortOrder switch
            {
                "title_asc" => query.OrderBy(m => m.Title).ThenBy(m => m.Id),
                "title_desc" => query.OrderByDescending(m => m.Title).ThenBy(m => m.Id),

                "release_asc" => query.OrderBy(m => m.ReleaseDate).ThenBy(m => m.Id),
                "release_desc" => query.OrderByDescending(m => m.ReleaseDate).ThenBy(m => m.Id),

                _ => query.OrderBy(m => m.Title).ThenBy(m => m.Id)
            };

            // Pagination
            const int pageSize = 12;

            var totalCount = await query.CountAsync();

            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // Ensure the requested page is within valid range
            page = Math.Max(1, Math.Min(page, Math.Max(totalPages, 1)));

            var movies = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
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

                SortOrder = sortOrder,

                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = totalPages,

                TotalCatalogMovies = totalCatalogMovies,
            };

            return View(viewModel);
        }
        public async Task<IActionResult> Details(int id)
        {
            var rigaTimeZone = GetRigaTimeZone();
            var now = DateTime.UtcNow;

            var movie = await _context.Movies
                .Where(m => m.Id == id && m.IsActive)
                .Select(m => new MovieDetailsViewModel
                {
                    Id = m.Id,
                    Title = m.Title,
                    Description = m.Description ?? string.Empty,
                    DurationMinutes = m.DurationMinutes,
                    ReleaseDate = m.ReleaseDate,
                    PosterUrl = m.PosterUrl,
                    AgeRating = m.AgeRating,

                    Genres = m.Genres
                        .Select(g => g.Name)
                        .ToList(),

                    Screenings = m.Screenings
                        .Where(s => s.IsActive && s.StartTime > now)
                        .OrderBy(s => s.StartTime)
                        .Select(s => new MovieDetailsScreeningViewModel
                        {
                            Id = s.Id,
                            StartTime = ConvertUtcToRigaTime(
                                s.StartTime, rigaTimeZone),
                            EndTime = ConvertUtcToRigaTime(
                                s.EndTime, rigaTimeZone),
                            CinemaHallName = s.CinemaHall.Name,
                            StandardPrice = s.StandardPrice,
                            VipPrice = s.VipPrice,
                            TotalSeats = s.CinemaHall.Seats
                                .Count(seat => seat.IsActive),
                            AvailableSeats = s.CinemaHall.Seats
                                .Count(seat =>
                                    seat.IsActive &&
                                    !_context.OrderItems.Any(oi =>
                                        oi.ScreeningId == s.Id &&
                                        oi.SeatId == seat.Id &&
                                        (oi.Order.Status == OrderStatus.Pending ||
                                         oi.Order.Status == OrderStatus.Paid)) &&
                                    !_context.SeatHolds.Any(sh =>
                                        sh.ScreeningId == s.Id &&
                                        sh.SeatId == seat.Id &&
                                        sh.ExpiresAt > now))
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (movie == null)
            {
                return NotFound();
            }

            return View(movie);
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