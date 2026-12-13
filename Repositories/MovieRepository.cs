using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Repositories;

public class MovieRepository(ApplicationDbContext context)
    : GenericRepository<Movie>(context), IMovieRepository
{
    public Task<List<Movie>> GetByGenreAsync(Guid genreId) =>
        Query().Where(movie => movie.GenreId == genreId).ToListAsync();

    public Task<List<Movie>> GetAvailableAsync() =>
        Query()
            .Include(movie => movie.Genre)
            .Where(movie => movie.IsAvailable)
            .ToListAsync();
}
