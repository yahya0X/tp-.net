using System.ComponentModel.DataAnnotations;

namespace ASPCoreFirstApp.Models
{
    public class Movie
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom du film est obligatoire.")]
        [StringLength(100, MinimumLength = 2, ErrorMessage = "Le nom doit contenir entre 2 et 100 caractères.")]
        [Display(Name = "Nom")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Image (URL)")]
        public string? ImageUrl { get; set; }

        // Foreign key to Genre (Genre.Id is now a Guid)
        [Display(Name = "Genre")]
        public Guid GenreId { get; set; }
        public Genre? Genre { get; set; }

        // Concurrency token: EF adds "AND IsAvailable = <old value>" to the UPDATE,
        // so two people cannot both rent the same movie.
        [ConcurrencyCheck]
        [Display(Name = "Disponible")]
        public bool IsAvailable { get; set; } = true;
    }
}
