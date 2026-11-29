using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        private readonly ApplicationDbContext _db;

        // Customers are still a static list in TP2 (TP3 moves them to their own database).
        private static readonly List<Customer> _customers = new List<Customer>
        {
            new Customer { Id = 1, Name = "Customer 1" },
            new Customer { Id = 2, Name = "Customer 2" },
            new Customer { Id = 3, Name = "Customer 3" }
        };

        public MovieController(ApplicationDbContext db)
        {
            _db = db;
        }

        // READ: list with genre, dynamic sorting and pagination
        // /Movie?sortOrder=name_desc&page=2&pageSize=5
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

        // READ: one movie (+ customers, through the ViewModel from TP1)
        [Route("Movie/Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var movie = await _db.Movies
                .Include(m => m.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (movie == null)
                return NotFound();

            var viewModel = new MovieCustomerViewModel
            {
                Movie = movie,
                Customers = _customers
            };

            return View(viewModel);
        }

        // CREATE
        // GET: /Movie/Create
        public async Task<IActionResult> Create()
        {
            await LoadGenresAsync();
            return View();
        }

        // POST: /Movie/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,ImageUrl,GenreId")] Movie movie)
        {
            if (!ModelState.IsValid)
            {
                await LoadGenresAsync(movie.GenreId);
                return View(movie);
            }

            _db.Movies.Add(movie);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // UPDATE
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

        // DELETE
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

        // TP1 routing exercises (kept)
        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month)
        {
            return Content("Year: " + year + ", Month: " + (month?.ToString() ?? "not specified"));
        }

        [Route("Movie/CustomerDetails/{id:int}")]
        public IActionResult CustomerDetails(int id)
        {
            var customer = _customers.FirstOrDefault(c => c.Id == id);

            if (customer == null)
                return Content("Client introuvable");

            return Content(customer.Name);
        }

        // Builds the genre dropdown (value = Id, text = Name).
        private async Task LoadGenresAsync(object? selectedGenreId = null)
        {
            var genres = await _db.Genres.AsNoTracking().OrderBy(g => g.Name).ToListAsync();
            ViewData["GenreId"] = new SelectList(genres, "Id", "Name", selectedGenreId);
        }
    }
}
