using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Models.ViewModels;
using ASPCoreFirstApp.Repositories;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services;

public class MovieService(
    IMovieRepository movieRepository,
    ApplicationDbContext catalogContext,
    RentalDbContext rentalContext) : IMovieService
{
    public Task<List<Movie>> GetMoviesByGenreAsync(string genreName)
    {
        return movieRepository.Query()
            .Include(movie => movie.Genre)
            .AsNoTracking()
            .Where(movie => movie.Genre != null && movie.Genre.Name == genreName)
            .ToListAsync();
    }

    public Task<List<Movie>> GetMoviesSortedByNameAsync()
    {
        return movieRepository.Query()
            .Include(movie => movie.Genre)
            .AsNoTracking()
            .OrderBy(movie => movie.Name)
            .ThenBy(movie => movie.Genre!.Name)
            .ToListAsync();
    }

    public Task<List<Movie>> GetMoviesByGenreIdAsync(Guid genreId) =>
        movieRepository.GetByGenreAsync(genreId);

    public async Task<MovieIndexViewModel> GetAvailableMoviesPagedAsync(
        Guid? genreId,
        string? sortOrder,
        int page,
        int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = pageSize is 5 or 10 or 20 ? pageSize : 5;

        IQueryable<Movie> moviesQuery = movieRepository.Query()
            .Include(movie => movie.Genre)
            .AsNoTracking()
            .Where(movie => movie.IsAvailable);

        if (genreId.HasValue)
        {
            moviesQuery = moviesQuery.Where(movie => movie.GenreId == genreId.Value);
        }

        IOrderedQueryable<Movie> orderedMovies = sortOrder switch
        {
            "name_desc" => moviesQuery.OrderByDescending(movie => movie.Name),
            "genre" => moviesQuery.OrderBy(movie => movie.Genre!.Name).ThenBy(movie => movie.Name),
            "genre_desc" => moviesQuery.OrderByDescending(movie => movie.Genre!.Name).ThenBy(movie => movie.Name),
            _ => moviesQuery.OrderBy(movie => movie.Name)
        };

        int totalMovies = await moviesQuery.CountAsync();
        int totalPages = Math.Max((int)Math.Ceiling(totalMovies / (double)pageSize), 1);
        page = Math.Min(page, totalPages);

        IQueryable<Movie> pagedQuery = orderedMovies
            .Skip((page - 1) * pageSize)
            .Take(pageSize);
        Console.WriteLine(pagedQuery.ToQueryString());
        List<Movie> movies = await pagedQuery.ToListAsync();

        return new MovieIndexViewModel
        {
            Movies = movies,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            SortOrder = sortOrder,
            GenreId = genreId
        };
    }

    public Task<List<MovieListItemVm>> GetMovieListAsync()
    {
        return movieRepository.Query()
            .AsNoTracking()
            .Select(movie => new MovieListItemVm
            {
                Name = movie.Name,
                GenreName = movie.Genre!.Name,
                IsAvailable = movie.IsAvailable
            })
            .ToListAsync();
    }

    public async Task<List<MovieCountByGenreVm>> GetMovieCountByGenreAsync()
    {
        var movieCounts = await movieRepository.Query()
            .GroupBy(movie => movie.GenreId)
            .Select(group => new { GenreId = group.Key, MovieCount = group.Count() })
            .ToDictionaryAsync(group => group.GenreId, group => group.MovieCount);

        List<Genre> genres = await catalogContext.Genres
            .AsNoTracking()
            .ToListAsync();

        return genres
            .Select(genre => new MovieCountByGenreVm
            {
                GenreId = genre.Id,
                GenreName = genre.Name,
                MovieCount = movieCounts.GetValueOrDefault(genre.Id)
            })
            .OrderByDescending(genre => genre.MovieCount)
            .ToList();
    }

    public Task<List<Movie>> SearchAsync(string? keyword, Guid? genreId, bool onlyAvailable)
    {
        IQueryable<Movie> movies = movieRepository.Query()
            .Include(movie => movie.Genre)
            .AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            string searchTerm = keyword.Trim().ToLowerInvariant();
            movies = movies.Where(movie => movie.Name.ToLower().Contains(searchTerm));
        }

        if (genreId.HasValue)
        {
            movies = movies.Where(movie => movie.GenreId == genreId.Value);
        }

        if (onlyAvailable)
        {
            movies = movies.Where(movie => movie.IsAvailable);
        }

        return movies.ToListAsync();
    }

    public Task<bool> CanDeleteGenreAsync(Guid genreId)
    {
        return catalogContext.Genres
            .AnyAsync(genre => genre.Id == genreId
                && genre.Movies.All(movie => movie.GenreId != genreId));
    }

    public Task<List<Rental>> GetLastRentalsAsync(int customerId, int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(n);

        return rentalContext.Rentals
            .AsNoTracking()
            .Where(rental => rental.CustomerId == customerId)
            .OrderByDescending(rental => rental.RentedAt)
            .Take(n)
            .ToListAsync();
    }

    public async Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(top);

        var rentalCounts = await rentalContext.Rentals
            .AsNoTracking()
            .GroupBy(rental => rental.MovieId)
            .Select(group => new { MovieId = group.Key, RentalCount = group.Count() })
            .OrderByDescending(group => group.RentalCount)
            .Take(top)
            .ToListAsync();

        int[] movieIds = rentalCounts.Select(group => group.MovieId).ToArray();
        Dictionary<int, string> movieNames = await movieRepository.Query()
            .Where(movie => movieIds.Contains(movie.Id))
            .ToDictionaryAsync(movie => movie.Id, movie => movie.Name);

        if (movieNames.Count != movieIds.Distinct().Count())
        {
            throw new InvalidOperationException("A rental refers to a movie missing from the catalog.");
        }

        return rentalCounts
            .Select(group => new MostRentedMovieVm
            {
                MovieId = group.MovieId,
                MovieName = movieNames[group.MovieId],
                RentalCount = group.RentalCount
            })
            .ToList();
    }

    public async Task<List<Movie>> GetNeverRentedMoviesAsync()
    {
        List<int> movieIds = await movieRepository.Query()
            .Select(movie => movie.Id)
            .ToListAsync();
        List<int> rentedMovieIds = await rentalContext.Rentals
            .Select(rental => rental.MovieId)
            .Distinct()
            .ToListAsync();
        List<int> neverRentedIds = movieIds.Except(rentedMovieIds).ToList();

        return await movieRepository.Query()
            .AsNoTracking()
            .Where(movie => neverRentedIds.Contains(movie.Id))
            .ToListAsync();
    }

    public async Task<double?> GetAverageRentalsPerCustomerAsync()
    {
        if (!await rentalContext.Customers.AnyAsync())
        {
            return null;
        }

        return await rentalContext.Customers
            .Select(customer => customer.Rentals.Count())
            .AverageAsync();
    }
}
