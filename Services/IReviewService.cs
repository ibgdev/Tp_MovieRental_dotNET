using ASPCoreFirstApp.Models;

namespace ASPCoreFirstApp.Services;

public interface IReviewService
{
    Task<IReadOnlyList<Review>> GetByMovieIdAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> GetAverageRatingAsync(int movieId);
}
