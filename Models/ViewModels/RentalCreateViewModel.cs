using Microsoft.AspNetCore.Mvc.Rendering;

namespace ASPCoreFirstApp.Models.ViewModels;

public class RentalCreateViewModel
{
    public int MovieId { get; set; }
    public int CustomerId { get; set; }
    public IEnumerable<SelectListItem> Movies { get; set; } = [];
    public IEnumerable<SelectListItem> Customers { get; set; } = [];
}
