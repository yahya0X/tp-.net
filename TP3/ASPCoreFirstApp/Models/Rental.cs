namespace ASPCoreFirstApp.Models
{
    public class Rental
    {
        public int Id { get; set; }

        // LOGICAL reference to Movie (another database): no navigation property, no foreign key
        public int MovieId { get; set; }

        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public DateTime RentedAt { get; set; }
    }
}
