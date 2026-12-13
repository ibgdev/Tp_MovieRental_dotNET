namespace ASPCoreFirstApp.Models.ViewModels;

public class MostRentedMovieVm
{
    public int MovieId { get; init; }
    public string MovieName { get; init; } = string.Empty;
    public int RentalCount { get; init; }
}
