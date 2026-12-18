using System.Security.Claims;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CinemaBookingSystem.Controllers
{
    [Authorize]
    public class TicketsController : Controller
    {
        private readonly OrderService _orderService;
        private readonly TicketPdfService _ticketPdfService;

        public TicketsController(
            OrderService orderService,
            TicketPdfService ticketPdfService)
        {
            _orderService = orderService;
            _ticketPdfService = ticketPdfService;
        }

        public async Task<IActionResult> Download(int orderId, Guid? ticketCode)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var order = await _orderService.GetOrderAsync(userId, orderId);

            if (order == null || order.Status != OrderStatus.Paid)
            {
                return NotFound();
            }

            if (ticketCode != null &&
                !order.Screenings.Any(s => s.Tickets.Any(t => t.TicketCode == ticketCode)))
            {
                return NotFound();
            }

            var pdf = _ticketPdfService.Generate(order, ticketCode);

            var fileName = ticketCode == null
                ? $"tickets-order-{order.OrderId}.pdf"
                : $"ticket-{order.OrderId}-{ticketCode.ToString()![..8]}.pdf";

            return File(pdf, "application/pdf", fileName);
        }
    }
}