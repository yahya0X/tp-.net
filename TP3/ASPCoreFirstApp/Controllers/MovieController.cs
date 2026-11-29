using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.Services;
using ASPCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _db;          // catalogue (SQL Server)
        private readonly RentalDbContext _rentalDb;         // rental (SQL Server, other database)
        private readonly RentalService _rentalService;      // touches both databases
        private readonly ReviewService _reviewService;      // MongoDB
        private readonly ILogger<MovieController> _logger;

        public MovieController(
            ApplicationDbContext db,
            RentalDbContext rentalDb,
            RentalService rentalService,
            ReviewService reviewService,
            ILogger<MovieController> logger)
        {
            _db = db;
            _rentalDb = rentalDb;
            _rentalService = rentalService;
            _reviewService = reviewService;
            _logger = logger;
        }

        // ---------------------------------------------------------------
        // READ: list with genre name, dynamic sorting and pagination
        // /Movie?sortOrder=name_desc&page=2&pageSize=5
        // ---------------------------------------------------------------
        [Route("Movie")]
        [Route("Movie/Index")]
        public async Task<IActionResult> Index(string? sortOrder, int page = 1, int pageSize = 5)
        {
            sortOrder = string.IsNullOrEmpty(sortOrder) ? "id" : sortOrder;
            pageSize = Math.Clamp(pageSize, 1, 50);

            ViewData["CurrentSort"] = sortOrder;
            ViewData["IdSort"] = sortOrder == "id" ? "id_desc" : "id";
            ViewData["NameSort"] = sortOrder == "name" ? "name_desc" : "name";
            ViewData["GenreSort"] = sortOrder == "genre" ? "genre_desc" : "genre";

            IQueryable<Movie> query = _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking();

            query = sortOrder switch
            {
                "id_desc" => query.OrderByDescending(m => m.Id),
                "name" => query.OrderBy(m => m.Name).ThenBy(m => m.Id),
                "name_desc" => query.OrderByDescending(m => m.Name).ThenBy(m => m.Id),
                "genre" => query.OrderBy(m => m.Genre!.Name).ThenBy(m => m.Id),
                "genre_desc" => query.OrderByDescending(m => m.Genre!.Name).ThenBy(m => m.Id),
                _ => query.OrderBy(m => m.Id)
            };

            var movies = await PaginatedList<Movie>.CreateAsync(query, page, pageSize);
            return View(movies);
        }

        // ---------------------------------------------------------------
        // READ: one movie (SQL Server) + its reviews and average (MongoDB)
        // ---------------------------------------------------------------
        [Route("Movie/Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
                return NotFound();

            return View(await BuildDetailsViewModelAsync(movie));
        }

        // ---------------------------------------------------------------
        // CREATE
        // ---------------------------------------------------------------
        // GET: /Movie/Create
        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View();
        }

        // POST: /Movie/Create   (IsAvailable is not in Bind: it defaults to true)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,ImageUrl,GenreId")] Movie movie)
        {
            await ValidateGenreAsync(movie);

            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            movie.IsAvailable = true;
            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // UPDATE
        // ---------------------------------------------------------------
        // GET: /Movie/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var movie = await _db.Movies.FindAsync(id);
            if (movie == null)
                return NotFound();

            await LoadGenresAsync(movie.GenreId);
            return View(movie);
        }

        // POST: /Movie/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,ImageUrl,GenreId")] Movie movie)
        {
            if (id != movie.Id)
                return NotFound();

            await ValidateGenreAsync(movie);

            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            var existing = await _db.Movies.FindAsync(id);
            if (existing == null)
                return NotFound();

            existing.Name = movie.Name;
            existing.ImageUrl = movie.ImageUrl;
            existing.GenreId = movie.GenreId;

            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // DELETE
        // ---------------------------------------------------------------
        // GET: /Movie/Delete/5  (confirmation page)
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
                return NotFound();

            return View(movie);
        }

        // POST: /Movie/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var movie = await _db.Movies.FindAsync(id);
            if (movie != null)
            {
                _db.Movies.Remove(movie);
                await _db.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------
        // RENT (touches both SQL Server databases, see RentalService)
        // ---------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Rent(int movieId, int customerId)
        {
            var result = await _rentalService.RentAsync(movieId, customerId);

            if (result.Success)
                TempData["Success"] = result.Message;
            else
                TempData["Error"] = result.Message;

            return RedirectToAction(nameof(Details), new { id = movieId });
        }

        // ---------------------------------------------------------------
        // ADD A REVIEW (MongoDB)
        // ---------------------------------------------------------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddReview([Bind(Prefix = "NewReview")] ReviewInputModel input)
        {
            var movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == input.MovieId);

            if (movie == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View("Details", await BuildDetailsViewModelAsync(movie, input));

            var review = new Review
            {
                MovieId = input.MovieId,
                Author = input.Author.Trim(),
                Rating = input.Rating,
                Comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim(),
                Tags = (input.Tags ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList(),
                // Optional fields are only stored when filled in: documents can have different shapes.
                Spoiler = input.Spoiler ? true : null,
                Language = string.IsNullOrWhiteSpace(input.Language) ? null : input.Language.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await _reviewService.AddAsync(review);
                TempData["Success"] = "Merci ! Votre avis a été enregistré.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not save review in MongoDB.");
                TempData["Error"] = "Impossible d'enregistrer l'avis pour le moment (MongoDB injoignable).";
            }

            return RedirectToAction(nameof(Details), new { id = input.MovieId });
        }

        // ---------------------------------------------------------------
        // TP1 routing exercises (kept)
        // ---------------------------------------------------------------
        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month)
        {
            return Content("Year: " + year + ", Month: " + (month?.ToString() ?? "not specified"));
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------
        private async Task<MovieDetailsViewModel> BuildDetailsViewModelAsync(Movie movie, ReviewInputModel? input = null)
        {
            var vm = new MovieDetailsViewModel
            {
                Movie = movie,
                NewReview = input ?? new ReviewInputModel { MovieId = movie.Id }
            };

            // Customers (rental database) for the "Louer" dropdown
            var customers = await _rentalDb.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();
            vm.Customers = new SelectList(customers, "Id", "Name");

            // Reviews (MongoDB). If Mongo is down, the page still loads.
            try
            {
                vm.Reviews = await _reviewService.GetByMovieAsync(movie.Id);
                vm.AverageRating = await _reviewService.GetAverageRatingAsync(movie.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "MongoDB unavailable while loading reviews for movie {MovieId}.", movie.Id);
                vm.ReviewsError = "Les avis sont momentanément indisponibles (MongoDB injoignable).";
            }

            return vm;
        }

        // The genre must exist; replaces the default binding message with a French one.
        private async Task ValidateGenreAsync(Movie movie)
        {
            if (movie.GenreId == Guid.Empty || !await _db.Genres.AnyAsync(g => g.Id == movie.GenreId))
            {
                ModelState.Remove(nameof(Movie.GenreId));
                ModelState.AddModelError(nameof(Movie.GenreId), "Veuillez choisir un genre.");
            }
        }

        private async Task LoadGenresAsync(object? selectedGenreId = null)
        {
            var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
            ViewData["GenreId"] = new SelectList(genres, "Id", "Name", selectedGenreId);
        }
    }
}
