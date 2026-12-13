using ASPCoreFirstApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers
{
    public class GenreController : Controller
    {
        private readonly ApplicationDbContext _context;
        public GenreController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        => View(await _context.Genres.AsNoTracking().ToListAsync());

        [Authorize(Roles = "Admin")]
        public IActionResult Create() => View();

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name")] Genre genre)
        {
            if (!ModelState.IsValid) return View(genre);
            genre.Id = Guid.NewGuid();
            _context.Genres.Add(genre);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(Guid id)
        {
            Genre? genre = await _context.Genres.FindAsync(id);
            return genre is null ? NotFound() : View(genre);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Guid id, [Bind("Id,Name")] Genre genre)
        {
            if (id != genre.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(genre);
            }

            Genre? existingGenre = await _context.Genres.FindAsync(id);
            if (existingGenre is null)
            {
                return NotFound();
            }

            existingGenre.Name = genre.Name;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(Guid id)
        {
            Genre? genre = await _context.Genres.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id);
            return genre is null ? NotFound() : View(genre);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(Guid id)
        {
            Genre? genre = await _context.Genres.FindAsync(id);
            if (genre is null)
            {
                return NotFound();
            }

            if (await _context.Movies.AnyAsync(movie => movie.GenreId == id))
            {
                ModelState.AddModelError(string.Empty, "Ce genre ne peut pas être supprimé, car il est utilisé par un film.");
                return View("Delete", genre);
            }

            _context.Genres.Remove(genre);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
