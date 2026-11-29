using ASPCoreFirstApp.Models;
using MongoDB.Driver;

namespace ASPCoreFirstApp.Services
{
    // Reads and writes customer reviews in MongoDB
    public class ReviewService
    {
        private readonly IMongoCollection<Review> _reviews;

        public ReviewService(IMongoClient client, IConfiguration config)
        {
            var database = client.GetDatabase(config["MongoDb:DatabaseName"] ?? "CinemaReviews");
            _reviews = database.GetCollection<Review>(config["MongoDb:ReviewsCollection"] ?? "reviews");
        }

        // All reviews of one movie, newest first
        public async Task<List<Review>> GetByMovieAsync(int movieId)
        {
            return await _reviews
                .Find(r => r.MovieId == movieId)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();
        }

        // Insert one review
        public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

        // Average rating of one movie (null when there is no review yet)
        public async Task<double?> GetAverageRatingAsync(int movieId)
        {
            var result = await _reviews.Aggregate()
                .Match(r => r.MovieId == movieId)
                .Group(r => r.MovieId, g => new { Average = g.Average(x => x.Rating) })
                .FirstOrDefaultAsync();

            return result?.Average;
        }
    }
}
