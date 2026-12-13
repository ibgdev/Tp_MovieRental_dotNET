using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Models.ViewModels;

public class MovieIndexViewModel
{
    public IReadOnlyList<Movie> Movies { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages { get; init; }
    public string? SortOrder { get; init; }
    public Guid? GenreId { get; init; }

    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}
