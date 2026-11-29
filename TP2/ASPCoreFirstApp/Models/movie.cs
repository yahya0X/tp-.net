namespace ASPCoreFirstApp.Models
{
    public class Movie
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }

        public int GenreId { get; set; }
        public Genre? Genre { get; set; }
    }
}
