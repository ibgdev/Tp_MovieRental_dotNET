using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace ASPCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IReviewService _reviewService;
        private readonly IMovieService _movieService;
        private readonly UserManager<ApplicationUser> _userManager;

        public MovieController(
            ApplicationDbContext context,
            IReviewService reviewService,
            IMovieService movieService,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _reviewService = reviewService;
            _movieService = movieService;
            _userManager = userManager;
        }

        // GET: /<controller>/
        [AllowAnonymous]
        public async Task<IActionResult> Index(
            Guid? genreId,
            string? sortOrder,
            int page = 1,
            int pageSize = 5)
        {
            return View(await _movieService.GetAvailableMoviesPagedAsync(
                genreId,
                sortOrder,
                page,
                pageSize));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            Movie? movie = await _context.Movies.FindAsync(id);

            if (movie is null)
            {
                return NotFound();
            }

            await LoadGenres(movie.GenreId);
            return View(movie);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,GenreId")] Movie movie)
        {
            if (id != movie.Id)
            {
                return NotFound();
            }

            Movie? existingMovie = await _context.Movies.FindAsync(id);
            if (existingMovie is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await LoadGenres(movie.GenreId);
                return View(movie);
            }

            List<Guid> genreIds = await _context.Genres
                .AsNoTracking()
                .Select(genre => genre.Id)
                .ToListAsync();
            if (!genreIds.Contains(movie.GenreId))
            {
                ModelState.AddModelError(nameof(movie.GenreId), "Sélectionnez un genre valide.");
                await LoadGenres(movie.GenreId);
                return View(movie);
            }

            existingMovie.Name = movie.Name;
            existingMovie.GenreId = movie.GenreId;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            Movie? movie = await _context.Movies
                .Include(movie => movie.Genre)
                .AsNoTracking()
                .SingleOrDefaultAsync(movie => movie.Id == id);

            if (movie is null)
            {
                return NotFound();
            }

            return View(movie);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            Movie? movie = await _context.Movies.FindAsync(id);

            if (movie is not null)
            {
                _context.Movies.Remove(movie);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            Movie? movie = await _context.Movies
                .Include(movie => movie.Genre)
                .AsNoTracking()
                .SingleOrDefaultAsync(m => m.Id == id);

            if (movie is null)
            {
                return NotFound();
            }

            IReadOnlyList<Review> reviews = [];
            double? averageRating = null;
            ApplicationUser? currentUser = await _userManager.GetUserAsync(User);

            reviews = await _reviewService.GetByMovieIdAsync(id);
            averageRating = await _reviewService.GetAverageRatingAsync(id);

            MovieCustomerViewModel movieCustomerViewModel = new MovieCustomerViewModel
            {
                Movie = movie,
                Reviews = reviews,
                AverageRating = averageRating,
                CanRent = currentUser?.CustomerId is not null,
            };
            return View(movieCustomerViewModel);
        }

        private List<Customer> GetCustomers()
        {
            return new List<Customer>
            {
                new Customer { Id = 1, Name = "Customer 1" },
                new Customer { Id = 2, Name = "Customer 2" },
                new Customer { Id = 3, Name = "Customer 3" }
            };
        }

        public IActionResult CustomerDetails(int id)
        {
            List<Customer> customers = GetCustomers();
            Customer? customer = customers.FirstOrDefault(c => c.Id == id);
            if (customer == null)
            {
                return Content("Client introuvable");
            }
            return View(customer);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            await LoadGenres();
            return View();
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,GenreId")] Movie movie)
        {
            List<Guid> genreIds = await _context.Genres
                .AsNoTracking()
                .Select(genre => genre.Id)
                .ToListAsync();
            bool genreExists = movie.GenreId != Guid.Empty
                && genreIds.Contains(movie.GenreId);

            if (!genreExists)
            {
                ModelState.AddModelError(nameof(movie.GenreId), "Sélectionnez un genre valide.");
            }

            if (!ModelState.IsValid)
            {
                await LoadGenres(movie.GenreId);
                return View(movie);
            }

            movie.IsAvailable = true;
            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private async Task LoadGenres(Guid? selectedGenreId = null)
        {
            ViewBag.GenreId = new SelectList(
                await _context.Genres.AsNoTracking().ToListAsync(),
                "Id",
                "Name",
                selectedGenreId);
        }

    }
}
