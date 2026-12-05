using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers;

public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalogContext;
    private readonly RentalDbContext _rentalContext;

    public RentalController(
        ApplicationDbContext catalogContext,
        RentalDbContext rentalContext)
    {
        _catalogContext = catalogContext;
        _rentalContext = rentalContext;
    }

    public async Task<IActionResult> Index()
    {
        List<Rental> rentals = await _rentalContext.Rentals
            .AsNoTracking()
            .OrderByDescending(rental => rental.RentedAt)
            .ToListAsync();

        Dictionary<int, string> movieNames = await _catalogContext.Movies
            .AsNoTracking()
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);
        Dictionary<int, string> customerNames = await _rentalContext.Customers
            .AsNoTracking()
            .ToDictionaryAsync(customer => customer.Id, customer => customer.Name);

        ViewBag.MovieNames = movieNames;
        ViewBag.CustomerNames = customerNames;
        return View(rentals);
    }

    public async Task<IActionResult> Create()
    {
        await LoadOptionsAsync();
        return View(new RentalCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RentalCreateViewModel model)
    {
        Movie? movie = await _catalogContext.Movies.FindAsync(model.MovieId);
        Customer? customer = await _rentalContext.Customers.FindAsync(model.CustomerId);

        if (movie is null || customer is null)
        {
            ModelState.AddModelError(string.Empty, "Le film ou le client sélectionné est introuvable.");
        }
        else if (!movie.IsAvailable)
        {
            ModelState.AddModelError(nameof(model.MovieId), "Ce film est déjà loué.");
        }

        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(model.MovieId, model.CustomerId);
            return View(model);
        }

        movie!.IsAvailable = false;
        _rentalContext.Rentals.Add(new Rental
        {
            MovieId = movie.Id,
            CustomerId = customer!.Id,
            RentedAt = DateTime.UtcNow
        });

        await _catalogContext.SaveChangesAsync();
        await _rentalContext.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadOptionsAsync(int? movieId = null, int? customerId = null)
    {
        ViewBag.MovieId = new SelectList(
            await _catalogContext.Movies
                .Where(movie => movie.IsAvailable)
                .AsNoTracking()
                .OrderBy(movie => movie.Name)
                .ToListAsync(),
            "Id",
            "Name",
            movieId);
        ViewBag.CustomerId = new SelectList(
            await _rentalContext.Customers
                .AsNoTracking()
                .OrderBy(customer => customer.Name)
                .ToListAsync(),
            "Id",
            "Name",
            customerId);
    }
}
