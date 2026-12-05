using System;

namespace ASPCoreFirstApp.Models.ViewModels;

public class MovieCustomerViewModel
{
    public required Movie Movie { get; set; }
    public required List<Customer> Customers { get; set; }
    public IReadOnlyList<Review> Reviews { get; init; } = [];
    public double? AverageRating { get; init; }
}
