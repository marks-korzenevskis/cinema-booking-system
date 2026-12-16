using CinemaBookingSystem.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CinemaBookingSystem.ViewComponents
{
    public class CartBadgeViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public CartBadgeViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal
                .FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Content(string.Empty);
            }

            var now = DateTime.UtcNow;

            // Same filter as the cart page, so the numbers always match.
            var seatCount = await _context.SeatHolds
                .AsNoTracking()
                .CountAsync(sh =>
                    sh.UserId == userId &&
                    sh.ExpiresAt > now &&
                    sh.Screening.IsActive &&
                    sh.Screening.StartTime > now);

            return View(seatCount);
        }
    }
}