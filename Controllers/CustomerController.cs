using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers;

public class CustomerController : Controller
{
    private readonly RentalDbContext _context;

    public CustomerController(RentalDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        IQueryable<Customer> query = _context.Customers
            .AsNoTracking()
            .Include(customer => customer.MembershipType)
            .OrderBy(customer => customer.Name);

        Console.WriteLine("Customer Index SQL (Include):");
        Console.WriteLine(query.ToQueryString());

        List<Customer> customers = await query.ToListAsync();
        return View(customers);
    }

    public async Task<IActionResult> Projection()
    {
        IQueryable<CustomerListItemViewModel> query = _context.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Name)
            .Select(customer => new CustomerListItemViewModel
            {
                Id = customer.Id,
                Name = customer.Name,
                Email = customer.Email,
                MembershipTypeName = customer.MembershipType!.Name,
                DiscountPercent = customer.MembershipType.DiscountPercent
            });

        Console.WriteLine("Customer Projection SQL:");
        Console.WriteLine(query.ToQueryString());

        return View("Projection", await query.ToListAsync());
    }

    public async Task<IActionResult> Create()
    {
        await LoadMembershipsAsync();
        return View(new Customer());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer customer)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Errors = ModelState.Values
                .SelectMany(value => value.Errors)
                .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? "La valeur saisie est invalide."
                    : error.ErrorMessage)
                .ToList();
            await LoadMembershipsAsync(customer.MembershipTypeId);
            return View(customer);
        }

        bool membershipExists = await _context.MembershipTypes
            .AnyAsync(membershipType => membershipType.Id == customer.MembershipTypeId);
        if (!membershipExists)
        {
            ModelState.AddModelError(nameof(customer.MembershipTypeId), "Le type d'abonnement sélectionné est invalide.");
            await LoadMembershipsAsync(customer.MembershipTypeId);
            return View(customer);
        }

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadMembershipsAsync(int? selectedMembershipId = null)
    {
        ViewBag.Memberships = await _context.MembershipTypes
            .AsNoTracking()
            .OrderBy(membershipType => membershipType.Name)
            .Select(membershipType => new SelectListItem
            {
                Text = membershipType.Name,
                Value = membershipType.Id.ToString(),
                Selected = membershipType.Id == selectedMembershipId
            })
            .ToListAsync();
    }
}
