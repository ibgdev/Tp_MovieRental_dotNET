namespace ASPCoreFirstApp.Models;

public class MongoSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "CinemaDb";
    public string ReviewsCollectionName { get; set; } = "reviews";
}
