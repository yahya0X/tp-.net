using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Services
{
    public record RentalResult(bool Success, string Message);

    // Renting a movie changes TWO databases:
    //   1. catalogue : Movie.IsAvailable = false
    //   2. rental    : a new Rental row
    // There is no transaction spanning both, so the operation is not atomic.
    // We make it safe with:
    //   - optimistic concurrency on Movie.IsAvailable (two people cannot rent the same movie)
    //   - a compensation step (undo step 1) if step 2 fails
    public class RentalService
    {
        private readonly ApplicationDbContext _catalog;
        private readonly RentalDbContext _rental;
        private readonly ILogger<RentalService> _logger;

        public RentalService(ApplicationDbContext catalog, RentalDbContext rental, ILogger<RentalService> logger)
        {
            _catalog = catalog;
            _rental = rental;
            _logger = logger;
        }

        public async Task<RentalResult> RentAsync(int movieId, int customerId)
        {
            // Cheap checks first, so we do not touch the catalogue for nothing.
            if (!await _rental.Customers.AnyAsync(c => c.Id == customerId))
                return new RentalResult(false, "Client introuvable.");

            var movie = await _catalog.Movies.FirstOrDefaultAsync(m => m.Id == movieId);
            if (movie == null)
                return new RentalResult(false, "Film introuvable.");

            if (!movie.IsAvailable)
                return new RentalResult(false, "Ce film n'est pas disponible.");

            // Step 1: reserve the movie in the catalogue.
            // IsAvailable is a concurrency token: if someone else changed it since we read it,
            // SaveChanges throws instead of overwriting.
            movie.IsAvailable = false;
            try
            {
                await _catalog.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return new RentalResult(false, "Ce film vient d'être loué par un autre client. Veuillez réessayer.");
            }

            // Step 2: record the rental in the other database.
            try
            {
                _rental.Rentals.Add(new Rental
                {
                    MovieId = movieId,
                    CustomerId = customerId,
                    RentedAt = DateTime.UtcNow
                });
                await _rental.SaveChangesAsync();

                return new RentalResult(true, "Location enregistrée avec succès.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Rental insert failed for movie {MovieId}, customer {CustomerId}. Compensating.", movieId, customerId);

                // Compensation: undo step 1 so the movie is not stuck as "unavailable".
                try
                {
                    movie.IsAvailable = true;
                    await _catalog.SaveChangesAsync();
                    return new RentalResult(false, "La location a échoué ; le film a été remis à disposition.");
                }
                catch (Exception compensationEx)
                {
                    _logger.LogCritical(compensationEx, "Compensation failed: movie {MovieId} is stuck as unavailable.", movieId);
                    return new RentalResult(false, "La location a échoué et le film n'a pas pu être remis à disposition automatiquement. Contactez un administrateur.");
                }
            }
        }
    }
}
