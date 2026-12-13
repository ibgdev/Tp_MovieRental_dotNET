namespace ASPCoreFirstApp.Models.ViewModels;

public class MovieCountByGenreVm
{
    public Guid GenreId { get; init; }
    public string GenreName { get; init; } = string.Empty;
    public int MovieCount { get; init; }
}
