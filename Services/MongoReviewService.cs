using ASPCoreFirstApp.Models;
using MongoDB.Driver;
using Microsoft.Extensions.Options;

namespace ASPCoreFirstApp.Services;

public class MongoReviewService : IReviewService
{
    private readonly IMongoCollection<Review> _reviews;

    public MongoReviewService(IOptions<MongoSettings> options)
    {
        MongoSettings settings = options.Value;
        MongoClientSettings clientSettings = MongoClientSettings.FromConnectionString(settings.ConnectionString);
        clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(2);
        MongoClient client = new(clientSettings);
        IMongoDatabase database = client.GetDatabase(settings.DatabaseName);
        _reviews = database.GetCollection<Review>(settings.ReviewsCollectionName);
    }

    public async Task<IReadOnlyList<Review>> GetByMovieIdAsync(int movieId)
    {
        return await _reviews.Find(review => review.MovieId == movieId)
            .SortByDescending(review => review.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(Review review)
    {
        await _reviews.InsertOneAsync(review);
    }

    public async Task<double?> GetAverageRatingAsync(int movieId)
    {
        List<int> ratings = await _reviews
            .Find(review => review.MovieId == movieId)
            .Project(review => review.Rating)
            .ToListAsync();

        return ratings.Count == 0 ? null : ratings.Average();
    }
}
