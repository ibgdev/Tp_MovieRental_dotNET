using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

namespace ASPCoreFirstApp.Controllers;

public class ReviewController : Controller
{
    private readonly ApplicationDbContext _catalogContext;
    private readonly IReviewService _reviewService;

    public ReviewController(ApplicationDbContext catalogContext, IReviewService reviewService)
    {
        _catalogContext = catalogContext;
        _reviewService = reviewService;
    }

    public async Task<IActionResult> Index(int movieId)
    {
        Movie? movie = await _catalogContext.Movies
            .Include(item => item.Genre)
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == movieId);

        if (movie is null)
        {
            return NotFound();
        }

        try
        {
            IReadOnlyList<Review> reviews = await _reviewService.GetByMovieIdAsync(movieId);
            return View(new ReviewViewModel { Movie = movie, Reviews = reviews });
        }
        catch (MongoException)
        {
            return View(new ReviewViewModel
            {
                Movie = movie,
                ErrorMessage = "MongoDB est indisponible. Démarrez MongoDB puis réessayez."
            });
        }
        catch (TimeoutException)
        {
            return View(new ReviewViewModel
            {
                Movie = movie,
                ErrorMessage = "MongoDB est indisponible. Démarrez MongoDB puis réessayez."
            });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int movieId,
        [Bind("Rating,Comment")] Review review,
        string? tags)
    {
        bool movieExists = await _catalogContext.Movies
            .AnyAsync(movie => movie.Id == movieId);
        if (!movieExists)
        {
            return NotFound();
        }

        if (review.Rating is < 1 or > 5)
        {
            ModelState.AddModelError(nameof(review.Rating), "La note doit être comprise entre 1 et 5.");
        }

        if (string.IsNullOrWhiteSpace(review.Comment))
        {
            ModelState.AddModelError(nameof(review.Comment), "Le commentaire est obligatoire.");
        }

        if (!ModelState.IsValid)
        {
            TempData["ReviewError"] = "La note doit être comprise entre 1 et 5 et le commentaire est obligatoire.";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        review.MovieId = movieId;
        review.CreatedAt = DateTime.UtcNow;
        review.Tags = (tags ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
        try
        {
            await _reviewService.AddAsync(review);
        }
        catch (MongoException)
        {
            TempData["ReviewError"] = "MongoDB est indisponible. L'avis n'a pas été enregistré.";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }
        catch (TimeoutException)
        {
            TempData["ReviewError"] = "MongoDB est indisponible. L'avis n'a pas été enregistré.";
            return RedirectToAction("Details", "Movie", new { id = movieId });
        }

        TempData["ReviewSuccess"] = "Votre avis a été enregistré.";
        return RedirectToAction("Details", "Movie", new { id = movieId });
    }
}
