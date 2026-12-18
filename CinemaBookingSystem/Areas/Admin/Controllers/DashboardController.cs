using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Admin.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTime.UtcNow;

            var model = new DashboardViewModel
            {
                TotalMovies = await _context.Movies.CountAsync(),

                UpcomingScreenings = await _context.Screenings
                    .CountAsync(s => s.IsActive && s.StartTime > now),

                PaidOrders = await _context.Orders
                    .CountAsync(o => o.Status == OrderStatus.Paid),

                TotalRevenue = await _context.Orders
                    .Where(o => o.Status == OrderStatus.Paid)
                    .SumAsync(o => (decimal?)o.TotalAmount) ?? 0,

                TotalUsers = await _context.Users.CountAsync()
            };

            const int chartDays = 30;
            var today = RigaTime.FromUtc(now).Date;
            var firstDay = today.AddDays(-(chartDays - 1));

            var paidOrders = await _context.Orders
                .Where(o => o.Status == OrderStatus.Paid
                            && o.OrderDate >= now.AddDays(-(chartDays + 1)))
                .Select(o => new { o.OrderDate, o.TotalAmount })
                .ToListAsync();

            var revenueByDay = paidOrders
                .GroupBy(o => RigaTime.FromUtc(o.OrderDate).Date)
                .ToDictionary(g => g.Key, g => g.Sum(o => o.TotalAmount));

            for (var i = 0; i < chartDays; i++)
            {
                var day = firstDay.AddDays(i);
                model.RevenueLabels.Add(day.ToString("dd.MM"));
                model.RevenueValues.Add(revenueByDay.TryGetValue(day, out var sum) ? sum : 0);
            }

            var recentOrders = await _context.Orders
                .AsNoTracking()
                .OrderByDescending(o => o.OrderDate)
                .Take(5)
                .Select(o => new
                {
                    o.Id,
                    CustomerName = o.User.FirstName + " " + o.User.LastName,
                    o.OrderDate,
                    o.TotalAmount,
                    o.Status
                })
                .ToListAsync();

            model.RecentOrders = recentOrders
                .Select(o => new DashboardOrderViewModel
                {
                    Id = o.Id,
                    CustomerName = o.CustomerName,
                    OrderDate = RigaTime.FromUtc(o.OrderDate),
                    TotalAmount = o.TotalAmount,
                    Status = o.Status
                })
                .ToList();

            var upcoming = await _context.Screenings
                .AsNoTracking()
                .Where(s => s.IsActive && s.StartTime > now)
                .OrderBy(s => s.StartTime)
                .Take(5)
                .Select(s => new
                {
                    MovieTitle = s.Movie.Title,
                    HallName = s.CinemaHall.Name,
                    s.StartTime,
                    SoldSeats = s.OrderItems.Count(oi => oi.Order.Status == OrderStatus.Paid),
                    TotalSeats = s.CinemaHall.Seats.Count(seat => seat.IsActive)
                })
                .ToListAsync();

            model.UpcomingScreeningsList = upcoming
                .Select(s => new DashboardScreeningViewModel
                {
                    MovieTitle = s.MovieTitle,
                    HallName = s.HallName,
                    StartTime = RigaTime.FromUtc(s.StartTime),
                    SoldSeats = s.SoldSeats,
                    TotalSeats = s.TotalSeats
                })
                .ToList();

            model.TopMovies = await _context.OrderItems
                .AsNoTracking()
                .Where(oi => oi.Order.Status == OrderStatus.Paid)
                .GroupBy(oi => new { oi.Screening.MovieId, oi.Screening.Movie.Title })
                .OrderByDescending(g => g.Count())
                .ThenBy(g => g.Key.Title)
                .Take(5)
                .Select(g => new DashboardTopMovieViewModel
                {
                    Title = g.Key.Title,
                    TicketsSold = g.Count(),
                    Revenue = g.Sum(oi => oi.Price)
                })
                .ToListAsync();

            return View(model);
        }
    }
}