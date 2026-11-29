using System.Text.Json;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Data
{
    // Catalogue context: Movie + Genre (Customer now lives in RentalDbContext)
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Movie> Movies => Set<Movie>();
        public DbSet<Genre> Genres => Set<Genre>();

        protected override void OnModelCreating(ModelBuilder mb)
        {
            base.OnModelCreating(mb);

            // 1-N relation Genre -> Movie (Fluent API).
            // Restrict: a genre that still has movies cannot be deleted (no silent cascade).
            mb.Entity<Movie>()
                .HasOne(m => m.Genre)
                .WithMany(g => g.Movies)
                .HasForeignKey(m => m.GenreId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---- Seed data ----
            // Genres come from a JSON file (copied to bin/ by the .csproj)
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "genres.json");
            var genres = JsonSerializer.Deserialize<List<Genre>>(
                             File.ReadAllText(path),
                             new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                         ?? new List<Genre>();

            mb.Entity<Genre>().HasData(genres);

            // Stable ids (never Guid.NewGuid() here). Only foreign keys, never navigations.
            var action = Guid.Parse("84ca0bcd-082c-49cb-aa77-ea2f1f5f8285");
            var scienceFiction = Guid.Parse("3f2b8c4e-5a1d-4e7b-9c60-1d2e3f4a5b6c");

            mb.Entity<Movie>().HasData(
                new Movie { Id = 1, Name = "Inception",    GenreId = scienceFiction, IsAvailable = true },
                new Movie { Id = 2, Name = "Gladiator",    GenreId = action,         IsAvailable = true },
                new Movie { Id = 3, Name = "Interstellar", GenreId = scienceFiction, IsAvailable = true });
        }
    }
}
