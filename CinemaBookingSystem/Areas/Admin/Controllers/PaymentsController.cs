using CinemaBookingSystem.Data;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Admin.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PaymentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PaymentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var payments = await _context.Payments
                .AsNoTracking()
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PaymentListItemViewModel
                {
                    Id = p.Id,
                    OrderId = p.OrderId,
                    CustomerName =
                        p.Order.User.FirstName + " " + p.Order.User.LastName,
                    Amount = p.Amount,
                    Method = p.PaymentMethod,
                    Status = p.Status,
                    TransactionReference = p.TransactionReference,
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();

            foreach (var payment in payments)
            {
                payment.CreatedAt = RigaTime.FromUtc(payment.CreatedAt);
            }

            return View(payments);
        }
    }
}