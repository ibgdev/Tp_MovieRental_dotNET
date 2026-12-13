using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class RentalService(
    ApplicationDbContext catalogContext,
    RentalDbContext rentalContext)
    : IRentalService
{
    private readonly ApplicationDbContext _catalogContext = catalogContext;
    private readonly RentalDbContext _rentalContext = rentalContext;

    public async Task<RentalResult> RentAsync(
        int movieId,
        int customerId
        )
    {

        int updatedMovies = await _catalogContext.Movies
            .Where(movie => movie.Id == movieId && movie.IsAvailable)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(movie => movie.IsAvailable, false)
                );

        if (updatedMovies == 0)
        {
            return new RentalResult(false, "Ce film n'est pas disponible.");
        }

        var rental = new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        };

        _rentalContext.Rentals.Add(rental);

        await _rentalContext.SaveChangesAsync();
        return new RentalResult(true);

    }

    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentalContext.Rentals
            .AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .Select(rental => new { rental.MovieId, rental.RentedAt })
            .ToListAsync();

        if (rentals.Count == 0)
        {
            return [];
        }

        int[] movieIds = rentals
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToArray();

        Dictionary<int, string> movieTitles = await _catalogContext.Movies
            .AsNoTracking()
            .Where(movie => movieIds.Contains(movie.Id))
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);

        return rentals.Select(rental =>
        {
            if (!movieTitles.TryGetValue(rental.MovieId, out string? title))
            {
                throw new InvalidOperationException(
                    $"Rental references movie {rental.MovieId}, which does not exist in the catalog.");
            }

            return new RentalHistoryItemVm
            {
                MovieTitle = title,
                RentedAt = rental.RentedAt
            };
        }).ToList();
    }
}