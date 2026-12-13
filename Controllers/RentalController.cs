using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using ASPCoreFirstApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers;

[Authorize]
public class RentalController : Controller
{
    private readonly ApplicationDbContext _catalogContext;
    private readonly RentalDbContext _rentalContext;
    private readonly IRentalService _rentalService;
    private readonly UserManager<ApplicationUser> _userManager;

    public RentalController(
        ApplicationDbContext catalogContext,
        RentalDbContext rentalContext,
        IRentalService rentalService,
        UserManager<ApplicationUser> userManager)
    {
        _catalogContext = catalogContext;
        _rentalContext = rentalContext;
        _rentalService = rentalService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);
        if (user?.CustomerId is not int customerId)
        {
            return View("Index", Array.Empty<RentalHistoryItemVm>());
        }

        return View("Index", await _rentalService.GetRentalHistoryAsync(customerId));
    }

    public Task<IActionResult> MesLocations() => Index();

    [HttpPost("/Rental/Louer/{movieId:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Louer(int movieId)
    {
        string? userId = _userManager.GetUserId(User);
        ApplicationUser? user = userId is null
            ? null
            : await _userManager.FindByIdAsync(userId);

        if (user?.CustomerId is not int customerId)
        {
            TempData["Error"] = "Votre compte n'est pas associé à un client.";
            return RedirectToAction(nameof(Index));
        }

        RentalResult result = await _rentalService.RentAsync(movieId, customerId);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.ErrorMessage ?? "La location a échoué.";
        }
        else
        {
            TempData["Success"] = "Le film a été loué avec succès.";
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Create()
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);
        if (user?.CustomerId is not int customerId)
        {
            if (!User.IsInRole("Admin"))
            {
                return Forbid();
            }

            await LoadOptionsAsync();
            return View(new RentalCreateViewModel());
        }

        await LoadOptionsAsync(customerId: customerId);
        return View(new RentalCreateViewModel { CustomerId = customerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RentalCreateViewModel model)
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Forbid();
        }

        if (user.CustomerId is int customerId)
        {
            model.CustomerId = customerId;
        }
        else if (!User.IsInRole("Admin"))
        {
            return Forbid();
        }

        bool customerExists = await _rentalContext.Customers
            .AnyAsync(customer => customer.Id == model.CustomerId);
        if (!customerExists)
        {
            ModelState.AddModelError(nameof(model.CustomerId), "Sélectionnez un client valide.");
        }

        if (ModelState.IsValid)
        {
            RentalResult result = await _rentalService.RentAsync(model.MovieId, model.CustomerId);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "La location a échoué.");
            }
        }

        if (!ModelState.IsValid)
        {
            await LoadOptionsAsync(model.MovieId, user.CustomerId);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        ApplicationUser? user = await _userManager.GetUserAsync(User);
        if (user?.CustomerId is not int customerId)
        {
            return Forbid();
        }

        RentalHistoryItemVm? rental = await _rentalService.GetRentalDetailsAsync(id, customerId);
        return rental is null ? NotFound() : View(rental);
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
        IQueryable<Customer> customers = _rentalContext.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Name);
        if (customerId is int selectedCustomerId)
        {
            customers = customers.Where(customer => customer.Id == selectedCustomerId);
        }

        ViewBag.CustomerId = new SelectList(
            await customers.ToListAsync(),
            "Id",
            "Name",
            customerId);
    }
}
