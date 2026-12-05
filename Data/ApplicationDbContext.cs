using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Models;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Genre>()
            .Property(genre => genre.Id)
            .HasConversion<string>();
        mb.Entity<Movie>()
            .Property(movie => movie.GenreId)
            .HasConversion<string>();

        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
        var genres = JsonSerializer.Deserialize<List<Genre>>(
            File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("The genre seed file is empty or invalid.");

        mb.Entity<Genre>().HasData(genres);

        var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
        var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

        mb.Entity<Movie>().HasData(
            new Movie { Id = 4, Name = "Inception", GenreId = scienceFiction, IsAvailable = true },
            new Movie { Id = 5, Name = "Gladiator", GenreId = action, IsAvailable = true },
            new Movie { Id = 6, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });
    }
}
