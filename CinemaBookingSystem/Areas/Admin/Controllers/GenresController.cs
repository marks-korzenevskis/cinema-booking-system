using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.ViewModels.Admin.Genres;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class GenresController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GenresController(ApplicationDbContext context)
        {
            _context = context;
        }
        public async Task<IActionResult> Index()
        {
            var genres = await _context.Genres
            .Include(g => g.Movies)
            .OrderBy(g => g.Name)
            .ToListAsync();

            return View(genres);
        }
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GenreViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var genre = new Genre
            {
                Name = model.Name
            };

            _context.Genres.Add(genre);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Genre created successfully!";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var genre = await _context.Genres.FindAsync(id);

            if (genre == null)
            {
                return NotFound();
            }

            var model = new GenreViewModel
            {
                Id = genre.Id,
                Name = genre.Name
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(GenreViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var genre = await _context.Genres.FindAsync(model.Id);

            if (genre == null)
            {
                return NotFound();
            }

            genre.Name = model.Name;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Genre updated successfully!";

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var genre = await _context.Genres
                .Include(g => g.Movies)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (genre == null)
            {
                return NotFound();
            }

            _context.Genres.Remove(genre);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Genre deleted successfully!";

            return RedirectToAction(nameof(Index));
        }
    }
}