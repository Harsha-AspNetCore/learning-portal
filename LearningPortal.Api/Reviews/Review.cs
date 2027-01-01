using System.Text.Json.Serialization;

// One student's review of one course, as a Cosmos DB item. The Functions project compiles this same file.
// The JSON names are fixed here, so that every serializer agrees: id, courseId, rating, comment and createdAt.
public record Review(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("courseId")] int CourseId,
    [property: JsonPropertyName("rating")] int Rating,
    [property: JsonPropertyName("comment")] string? Comment,
    [property: JsonPropertyName("createdAt")] DateTime CreatedAt);

// What the course page sends: a rating from one to five stars, and an optional comment.
public record ReviewRequest(int Rating, string? Comment);
