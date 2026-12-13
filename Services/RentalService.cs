using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ASPCoreFirstApp.Services;

public class RentalService(
    ApplicationDbContext catalogContext,
    RentalDbContext rentalContext,
    ILogger<RentalService> logger)
    : IRentalService
{
    private readonly ApplicationDbContext _catalogContext = catalogContext;
    private readonly RentalDbContext _rentalContext = rentalContext;
    private readonly ILogger<RentalService> _logger = logger;

    public async Task<RentalResult> RentAsync(int movieId, int customerId)
    {
        if (!await _rentalContext.Customers.AnyAsync(customer => customer.Id == customerId))
        {
            return new RentalResult(false, "Le client associé au compte est introuvable.");
        }

        Movie? movie = await _catalogContext.Movies.SingleOrDefaultAsync(item => item.Id == movieId);
        if (movie is null)
        {
            return new RentalResult(false, "Film introuvable.");
        }

        if (!movie.IsAvailable)
        {
            return new RentalResult(false, "Ce film n'est pas disponible.");
        }

        movie.IsAvailable = false;
        try
        {
            await _catalogContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new RentalResult(false, "Un autre client vient de louer ce film.");
        }

        _rentalContext.Rentals.Add(new Rental
        {
            MovieId = movieId,
            CustomerId = customerId,
            RentedAt = DateTime.UtcNow
        });

        try
        {
            await _rentalContext.SaveChangesAsync();
            return new RentalResult(true);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Could not save rental for movie {MovieId}; restoring availability.", movieId);
            movie.IsAvailable = true;
            await _catalogContext.SaveChangesAsync();
            return new RentalResult(false, "La location n'a pas pu être enregistrée.");
        }
    }

    public async Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId)
    {
        var rentals = await _rentalContext.Rentals
            .AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .Select(rental => new { rental.Id, rental.MovieId, rental.RentedAt })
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
                RentalId = rental.Id,
                MovieTitle = title,
                RentedAt = rental.RentedAt
            };
        }).ToList();
    }

    public async Task<RentalHistoryItemVm?> GetRentalDetailsAsync(int rentalId, int customerId)
    {
        var rental = await _rentalContext.Rentals
            .AsNoTracking()
            .Where(item => item.Id == rentalId && item.CustomerId == customerId)
            .Select(item => new { item.Id, item.MovieId, item.RentedAt })
            .SingleOrDefaultAsync();

        if (rental is null)
        {
            return null;
        }

        string? movieTitle = await _catalogContext.Movies
            .AsNoTracking()
            .Where(movie => movie.Id == rental.MovieId)
            .Select(movie => movie.Name)
            .SingleOrDefaultAsync();

        if (movieTitle is null)
        {
            throw new InvalidOperationException(
                $"Rental {rental.Id} references movie {rental.MovieId}, which does not exist in the catalog.");
        }

        return new RentalHistoryItemVm
        {
            RentalId = rental.Id,
            MovieTitle = movieTitle,
            RentedAt = rental.RentedAt
        };
    }
}