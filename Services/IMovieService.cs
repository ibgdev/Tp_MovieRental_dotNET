using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;

namespace ASPCoreFirstApp.Services;

public interface IMovieService
{
    Task<List<Movie>> GetMoviesByGenreAsync(string genreName);
    Task<List<Movie>> GetMoviesSortedByNameAsync();
    Task<List<Movie>> GetMoviesByGenreIdAsync(Guid genreId);
    Task<MovieIndexViewModel> GetAvailableMoviesPagedAsync(
        Guid? genreId,
        string? sortOrder,
        int page,
        int pageSize);
    Task<List<MovieListItemVm>> GetMovieListAsync();
    Task<List<MovieCountByGenreVm>> GetMovieCountByGenreAsync();
    Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable);
    Task<bool> CanDeleteGenreAsync(Guid genreId);
    Task<List<Rental>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
    Task<double?> GetAverageRentalsPerCustomerAsync();
}
