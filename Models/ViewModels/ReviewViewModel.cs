using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Models.ViewModels;

public class ReviewViewModel
{
    public Movie Movie { get; init; } = new();
    public IReadOnlyList<Review> Reviews { get; init; } = [];
    public Review NewReview { get; init; } = new();
    public string? ErrorMessage { get; init; }
}
