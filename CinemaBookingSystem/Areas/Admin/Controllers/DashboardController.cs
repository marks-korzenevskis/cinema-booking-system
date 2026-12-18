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

            return View(model);
        }
    }
}