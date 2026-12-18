using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using CinemaBookingSystem.ViewModels.Admin.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private static readonly string[] AllowedRoles = { "Admin", "Customer" };
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public UsersController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var now = DateTimeOffset.UtcNow;

            var currentUserId = _userManager.GetUserId(User);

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
                    IsCurrentUser = u.Id == currentUserId,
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
        public async Task<IActionResult> Details(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            var roles = await _userManager.GetRolesAsync(user);

            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.UserId == id)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var model = new UserDetailsViewModel
            {
                Id = user.Id,
                FullName = $"{user.FirstName} {user.LastName}",
                Email = user.Email ?? string.Empty,
                Role = roles.FirstOrDefault() ?? "Customer",
                IsDeactivated = user.LockoutEnd != null && user.LockoutEnd > DateTimeOffset.UtcNow,
                IsCurrentUser = user.Id == _userManager.GetUserId(User),
                Orders = orders.Select(o => new UserOrderViewModel
                {
                    Id = o.Id,
                    OrderDate = RigaTime.FromUtc(o.OrderDate),
                    TotalAmount = o.TotalAmount,
                    Status = o.Status.ToString()
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(string id, string role)
        {
            if (!AllowedRoles.Contains(role))
            {
                return BadRequest();
            }

            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["ErrorMessage"] = "You cannot change your own role.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Contains(role) && currentRoles.Count == 1)
            {
                return RedirectToAction(nameof(Details), new { id });
            }


            if (!currentRoles.Contains(role))
            {
                var addResult = await _userManager.AddToRoleAsync(user, role);
                if (!addResult.Succeeded)
                {
                    TempData["ErrorMessage"] = "Could not change the role.";
                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            var toRemove = currentRoles.Where(r => r != role).ToList();
            if (toRemove.Any())
            {
                await _userManager.RemoveFromRolesAsync(user, toRemove);
            }

            await _userManager.UpdateSecurityStampAsync(user);

            TempData["SuccessMessage"] = $"Role changed to {role}.";
            return RedirectToAction(nameof(Details), new { id });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["ErrorMessage"] = "You cannot deactivate your own account.";
                return RedirectToAction(nameof(Index));
            }

            var isDeactivated = user.LockoutEnd != null
                && user.LockoutEnd > DateTimeOffset.UtcNow;

            if (isDeactivated)
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
                await _userManager.ResetAccessFailedCountAsync(user);
                TempData["SuccessMessage"] = "User activated successfully!";
            }
            else
            {
                await _userManager.SetLockoutEnabledAsync(user, true);
                await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                TempData["SuccessMessage"] = "User deactivated successfully!";
            }

            await _userManager.UpdateSecurityStampAsync(user);

            return RedirectToAction(nameof(Index));
        }
    }
}