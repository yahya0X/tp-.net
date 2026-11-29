using ASPCoreFirstApp.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ASPCoreFirstApp.ViewModels
{
    // Everything the movie Details page needs, from three sources:
    //   Movie            -> SQL Server (catalogue)
    //   Customers        -> SQL Server (rental database), for the "Louer" dropdown
    //   Reviews/Average  -> MongoDB
    public class MovieDetailsViewModel
    {
        public Movie Movie { get; set; } = new Movie();

        public SelectList Customers { get; set; } = new SelectList(new List<Customer>(), "Id", "Name");

        public List<Review> Reviews { get; set; } = new();
        public double? AverageRating { get; set; }

        // Set when MongoDB cannot be reached, so the page still loads
        public string? ReviewsError { get; set; }

        public ReviewInputModel NewReview { get; set; } = new ReviewInputModel();
    }
}
