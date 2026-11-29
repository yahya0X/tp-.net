using ASPCoreFirstApp.Data;
using ASPCoreFirstApp.Models;
using ASPCoreFirstApp.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ASPCoreFirstApp.Controllers
{
    public class CustomerController : Controller
    {
        private readonly RentalDbContext _db;
        private readonly ILogger<CustomerController> _logger;

        public CustomerController(RentalDbContext db, ILogger<CustomerController> logger)
        {
            _db = db;
            _logger = logger;
        }

        // Method 1: Include. Loads full Customer and MembershipType entities.
        // GET: /Customer
        public async Task<IActionResult> Index()
        {
            var query = _db.Customers
                .AsNoTracking()
                .Include(c => c.MembershipType)
                .OrderBy(c => c.Name);

            // Visible in the Visual Studio "Output" window (Show output from: ASP.NET Core Web Server)
            _logger.LogInformation("SQL (Include):\n{Sql}", query.ToQueryString());

            var customers = await query.ToListAsync();

            var items = customers.Select(c => new CustomerListItem
            {
                Id = c.Id,
                Name = c.Name,
                Email = c.Email,
                MembershipName = c.MembershipType?.Name ?? "",
                DiscountPercent = c.MembershipType?.DiscountPercent ?? 0
            }).ToList();

            return View(items);
        }

        // Method 2: Select into a ViewModel. SQL only reads the columns we need.
        // GET: /Customer/Light
        public async Task<IActionResult> Light()
        {
            var query = _db.Customers
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .Select(c => new CustomerListItem
                {
                    Id = c.Id,
                    Name = c.Name,
                    Email = c.Email,
                    MembershipName = c.MembershipType!.Name,
                    DiscountPercent = c.MembershipType!.DiscountPercent
                });

            _logger.LogInformation("SQL (Select):\n{Sql}", query.ToQueryString());

            return View("Index", await query.ToListAsync());
        }

        // GET: /Customer/Create
        public async Task<IActionResult> Create()
        {
            await LoadMembershipsAsync();
            return View();
        }

        // POST: /Customer/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Email,MembershipTypeId")] Customer c)
        {
            if (!ModelState.IsValid)
            {
                await LoadMembershipsAsync();

                // Every binding/validation error message collected by ModelState
                ViewBag.Errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return View(c);
            }

            _db.Customers.Add(c);
            await _db.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private async Task LoadMembershipsAsync()
        {
            ViewBag.Memberships = await _db.MembershipTypes
                .AsNoTracking()
                .Select(m => new SelectListItem { Text = m.Name, Value = m.Id.ToString() })
                .ToListAsync();
        }
    }
}
