using CinemaBookingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace CinemaBookingSystem.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly SeatHoldService _seatHoldService;
        private readonly CheckoutService _checkoutService;
        private readonly OrderService _orderService;

        public CheckoutController(
            SeatHoldService seatHoldService,
            CheckoutService checkoutService,
            OrderService orderService)
        {
            _seatHoldService = seatHoldService;
            _checkoutService = checkoutService;
            _orderService = orderService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var cart = await _seatHoldService.GetCartAsync(userId);

            if (!cart.Groups.Any())
            {
                TempData["WarningMessage"] = "Your cart is empty.";

                return RedirectToAction("Index", "Cart");
            }

            return View(cart);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Pay(
            int expectedTotalCents, bool simulateSuccess)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var result = await _checkoutService.PlaceOrderAsync(
                userId,
                simulateSuccess,
                expectedTotalCents / 100m);

            if (!result.Success)
            {
                TempData["ErrorMessage"] = result.Error;

                return RedirectToAction("Index", "Cart");
            }

            return RedirectToAction(nameof(Confirmation), new { id = result.OrderId });
        }
        public async Task<IActionResult> Confirmation(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            var viewModel = await _orderService.GetOrderAsync(userId, id);

            if (viewModel == null)
            {
                return NotFound();
            }

            return View(viewModel);
        }
    }
}