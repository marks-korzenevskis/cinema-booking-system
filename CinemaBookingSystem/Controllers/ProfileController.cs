using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Profile;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CinemaBookingSystem.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orderService;

        public ProfileController(
            ApplicationDbContext context,
            OrderService orderService)
        {
            _context = context;
            _orderService = orderService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var user = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => new { u.FirstName, u.LastName, u.Email })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound();
            }

            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new OrderListItemViewModel
                {
                    OrderId = o.Id,
                    OrderDate = o.OrderDate,
                    Status = o.Status,
                    SeatCount = o.OrderItems.Count,
                    TotalAmount = o.TotalAmount
                })
                .ToListAsync();

            foreach (var order in orders)
            {
                order.OrderDate = RigaTime.FromUtc(order.OrderDate);
            }

            var now = DateTime.UtcNow;

            var upcomingItems = await _context.OrderItems
                .AsNoTracking()
                .Where(oi =>
                    oi.Order.UserId == userId &&
                    oi.Order.Status == OrderStatus.Paid &&
                    oi.IsActive &&
                    oi.Screening.StartTime > now)
                .OrderBy(oi => oi.Screening.StartTime)
                .ThenBy(oi => oi.Seat.RowNumber)
                .ThenBy(oi => oi.Seat.SeatNumber)
                .Select(oi => new
                {
                    oi.OrderId,
                    oi.ScreeningId,
                    MovieTitle = oi.Screening.Movie.Title,
                    CinemaHallName = oi.Screening.CinemaHall.Name,
                    oi.Screening.StartTime,
                    oi.Screening.EndTime,
                    oi.Seat.RowNumber,
                    oi.Seat.SeatNumber,
                    oi.Seat.SeatType
                })
                .ToListAsync();

            var upcomingTickets = upcomingItems
                .GroupBy(i => new { i.OrderId, i.ScreeningId })
                .Select(g =>
                {
                    var first = g.First();

                    return new UpcomingTicketViewModel
                    {
                        OrderId = first.OrderId,
                        MovieTitle = first.MovieTitle,
                        CinemaHallName = first.CinemaHallName,
                        StartTime = RigaTime.FromUtc(first.StartTime),
                        EndTime = RigaTime.FromUtc(first.EndTime),
                        Seats = g.Select(i => new UpcomingSeatViewModel
                        {
                            SeatLabel = $"{i.RowNumber}{i.SeatNumber}",
                            SeatType = i.SeatType
                        }).ToList()
                    };
                })
                .ToList();

            var viewModel = new ProfileViewModel
            {
                FullName = $"{user.FirstName} {user.LastName}".Trim(),
                Email = user.Email ?? string.Empty,
                Orders = orders,
                UpcomingTickets = upcomingTickets
            };

            return View(viewModel);
        }
        public async Task<IActionResult> Order(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var order = await _orderService.GetOrderAsync(userId, id);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var result = await _orderService.CancelOrderAsync(userId, id);

            if (result.NotFound)
            {
                return NotFound();
            }

            if (result.Success)
            {
                TempData["SuccessMessage"] =
                    "Order cancelled. The seats have been released.";
            }
            else
            {
                TempData["ErrorMessage"] = result.Error;
            }

            return RedirectToAction(nameof(Order), new { id });
        }
    }
}