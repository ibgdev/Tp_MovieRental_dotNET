using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers;

[Authorize(Roles = "Admin")]
public class UserManagementController(UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        List<UserListItemViewModel> users = await userManager.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .Select(user => new UserListItemViewModel
            {
                Email = user.Email ?? string.Empty,
                City = user.City
            })
            .ToListAsync();

        return View(users);
    }
}
