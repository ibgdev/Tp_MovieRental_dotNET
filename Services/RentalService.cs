using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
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
}