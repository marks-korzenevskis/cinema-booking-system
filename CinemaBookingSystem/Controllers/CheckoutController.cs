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

        public CheckoutController(SeatHoldService seatHoldService)
        {
            _seatHoldService = seatHoldService;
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
    }
}