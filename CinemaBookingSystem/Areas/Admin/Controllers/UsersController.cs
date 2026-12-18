using CinemaBookingSystem.Data;
using CinemaBookingSystem.ViewModels.Admin.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTimeOffset.UtcNow;

            var users = await _context.Users
                .AsNoTracking()
                .OrderBy(u => u.LastName)
                .ThenBy(u => u.FirstName)
                .Select(u => new UserListItemViewModel
                {
                    Id = u.Id,
                    FullName = u.FirstName + " " + u.LastName,
                    Email = u.Email ?? string.Empty,
                    OrdersCount = u.Orders.Count(),
                    IsDeactivated = u.LockoutEnd != null && u.LockoutEnd > now
                })
                .ToListAsync();

            var userRoles = await (
                from ur in _context.UserRoles
                join r in _context.Roles on ur.RoleId equals r.Id
                select new { ur.UserId, RoleName = r.Name })
                .ToListAsync();

            var rolesByUser = userRoles
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.RoleName!).ToList());

            foreach (var user in users)
            {
                if (rolesByUser.TryGetValue(user.Id, out var roles))
                {
                    user.Roles = roles;
                }
            }

            return View(users);
        }
    }
}