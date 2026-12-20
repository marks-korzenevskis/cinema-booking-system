using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Admin.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly OrderService _orderService;

        public OrdersController(
            ApplicationDbContext context,
            OrderService orderService)
        {
            _context = context;
            _orderService = orderService;
        }

        public async Task<IActionResult> Index(
            string? searchTerm,
            OrderStatus? status,
            DateOnly? dateFrom,
            DateOnly? dateTo,
            string sortOrder = "date_desc")
        {
            var query = _context.Orders.AsNoTracking();

            // Search by order number, customer name or e-mail
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.Trim();
                var isNumber = int.TryParse(term, out var orderId);

                query = query.Where(o =>
                    (isNumber && o.Id == orderId) ||
                    EF.Functions.ILike(o.User.FirstName + " " + o.User.LastName, $"%{term}%") ||
                    EF.Functions.ILike(o.User.Email!, $"%{term}%"));
            }

            if (status.HasValue)
            {
                query = query.Where(o => o.Status == status.Value);
            }

            // Filter by date range (dates are Riga days, OrderDate is stored in UTC)
            if (dateFrom.HasValue)
            {
                var fromUtc = RigaTime.ToUtc(dateFrom.Value.ToDateTime(TimeOnly.MinValue));
                query = query.Where(o => o.OrderDate >= fromUtc);
            }

            if (dateTo.HasValue)
            {
                var toUtc = RigaTime.ToUtc(dateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue));
                query = query.Where(o => o.OrderDate < toUtc);
            }

            // Sorting (Id is the tie-breaker so the order is always stable)
            query = sortOrder switch
            {
                "date_asc" => query.OrderBy(o => o.OrderDate).ThenBy(o => o.Id),
                "total_desc" => query.OrderByDescending(o => o.TotalAmount).ThenBy(o => o.Id),
                "total_asc" => query.OrderBy(o => o.TotalAmount).ThenBy(o => o.Id),
                "customer_asc" => query.OrderBy(o => o.User.FirstName)
                                       .ThenBy(o => o.User.LastName)
                                       .ThenBy(o => o.Id),
                _ => query.OrderByDescending(o => o.OrderDate).ThenBy(o => o.Id)
            };

            var orders = await query
                .Select(o => new OrderListItemViewModel
                {
                    Id = o.Id,
                    CustomerName = o.User.FirstName + " " + o.User.LastName,
                    CustomerEmail = o.User.Email ?? string.Empty,
                    OrderDate = o.OrderDate,
                    SeatCount = o.OrderItems.Count,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status
                })
                .ToListAsync();

            foreach (var order in orders)
            {
                order.OrderDate = RigaTime.FromUtc(order.OrderDate);
            }

            var viewModel = new OrderListViewModel
            {
                SearchTerm = searchTerm,
                Status = status,
                DateFrom = dateFrom,
                DateTo = dateTo,
                SortOrder = sortOrder,
                Orders = orders
            };

            return View(viewModel);
        }
        public async Task<IActionResult> Details(int id)
        {
            var order = await _orderService.GetOrderForAdminAsync(id);

            if (order == null)
            {
                return NotFound();
            }
            // Customer and payments are not part of the shared order query.
            var extra = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Id == id)
                .Select(o => new
                {
                    o.UserId,
                    CustomerName = o.User.FirstName + " " + o.User.LastName,
                    CustomerEmail = o.User.Email ?? string.Empty,
                    Payment = o.Payments
                        .OrderBy(p => p.CreatedAt)
                        .Select(p => new OrderPaymentViewModel
                        {
                            Amount = p.Amount,
                            Status = p.Status,
                            Method = p.PaymentMethod,
                            TransactionReference = p.TransactionReference,
                            CreatedAt = p.CreatedAt,
                            ProcessedAt = p.ProcessedAt
                        })
                        .FirstOrDefault()
                })
                .FirstAsync();

            var payment = extra.Payment;

            if (payment != null)
            {
                payment.CreatedAt = RigaTime.FromUtc(payment.CreatedAt);

                if (payment.ProcessedAt != null)
                {
                    payment.ProcessedAt = RigaTime.FromUtc(payment.ProcessedAt.Value);
                }
            }

            return View(new OrderDetailsViewModel
            {
                Order = order,
                CustomerId = extra.UserId,
                CustomerName = extra.CustomerName,
                CustomerEmail = extra.CustomerEmail,
                Payment = extra.Payment
            });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _orderService.CancelOrderAsAdminAsync(id);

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

            return RedirectToAction(nameof(Details), new { id });
        }
    }
}