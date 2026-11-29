using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ASPCoreFirstApp.Controllers
{
    public class MovieController : Controller
    {
        private static readonly List<Customer> _customers = new List<Customer>
        {
            new Customer { Id = 1, Name = "Customer 1" },
            new Customer { Id = 2, Name = "Customer 2" },
            new Customer { Id = 3, Name = "Customer 3" }
        };

        private static readonly List<Movie> _movies = new List<Movie>
        {
            new Movie { Id = 1, Name = "Inception" },
            new Movie { Id = 2, Name = "The Matrix" },
            new Movie { Id = 3, Name = "Interstellar" },
            new Movie { Id = 4, Name = "Blade Runner 2049" }
        };

        // Attribute routing: /Movie and /Movie/Index
        [Route("Movie")]
        [Route("Movie/Index")]
        public IActionResult Index()
        {
            return View(_movies);
        }

        [Route("Movie/Edit/{id:int}")]
        public IActionResult Edit(int id)
        {
            return Content("Test Id " + id);
        }

        // /Movie/released/2020/03  (month optional, constrained)
        [Route("Movie/released/{year:int:length(4)}/{month:int:range(1,12)?}")]
        public IActionResult ByRelease(int year, int? month)
        {
            return Content("Year: " + year + ", Month: " + (month?.ToString() ?? "not specified"));
        }

        // One movie + the customers who booked it (ViewModel)
        [Route("Movie/Details/{id:int}")]
        public IActionResult Details(int id)
        {
            var movie = _movies.FirstOrDefault(m => m.Id == id);

            if (movie == null)
            {
                return NotFound();
            }

            var viewModel = new MovieCustomerViewModel
            {
                Movie = movie,
                Customers = _customers
            };

            return View(viewModel);
        }

        [Route("Movie/CustomerDetails/{id:int}")]
        public IActionResult CustomerDetails(int id)
        {
            var customer = _customers.FirstOrDefault(c => c.Id == id);

            if (customer == null)
            {
                return Content("Client introuvable");
            }

            return Content(customer.Name ?? "");
        }
    }
}
