using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ASPCoreFirstApp.Models
{
    // A MongoDB document. Optional fields are omitted when null, so documents
    // in the same collection can have different shapes (flexible schema).
    public class Review
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        // Logical reference to Movie.Id in SQL Server (no join possible across databases)
        [BsonElement("movieId")]
        public int MovieId { get; set; }

        [BsonElement("author")]
        public string Author { get; set; } = "";

        [BsonElement("rating")]
        public int Rating { get; set; }

        [BsonElement("comment")]
        [BsonIgnoreIfNull]
        public string? Comment { get; set; }

        [BsonElement("tags")]
        public List<string> Tags { get; set; } = new();

        [BsonElement("spoiler")]
        [BsonIgnoreIfNull]
        public bool? Spoiler { get; set; }

        [BsonElement("language")]
        [BsonIgnoreIfNull]
        public string? Language { get; set; }

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Any extra field found in a document is kept here instead of causing an error
        [BsonExtraElements]
        public BsonDocument? ExtraElements { get; set; }
    }
}
