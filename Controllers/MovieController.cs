using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace ASPCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IRentalService _rentalService;
        private readonly IReviewService _reviewService;
        private readonly IMovieService _movieService;

        public MovieController(
            ApplicationDbContext context,
            IRentalService rentalService,
            IReviewService reviewService,
            IMovieService movieService)
        {
            _context = context;
            _rentalService = rentalService;
            _reviewService = reviewService;
            _movieService = movieService;
        }

        // GET: /<controller>/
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

            reviews = await _reviewService.GetByMovieIdAsync(id);
            averageRating = await _reviewService.GetAverageRatingAsync(id);

            MovieCustomerViewModel movieCustomerViewModel = new MovieCustomerViewModel
            {
                Movie = movie,
                Customers = GetCustomers(),
                Reviews = reviews,
                AverageRating = averageRating,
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

        public async Task<IActionResult> Create()
        {
            await LoadGenres();
            return View();
        }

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int movieId, int customerId)
        {
            RentalResult result = await _rentalService.RentAsync(movieId, customerId);

            if (!result.Succeeded)
            {
                TempData["Error"] = result.ErrorMessage ?? "La location a échoué.";
            }
            else
            {
                TempData["Success"] = "Le film a été loué avec succès.";
            }

            return RedirectToAction(nameof(Details), new { id = movieId });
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
