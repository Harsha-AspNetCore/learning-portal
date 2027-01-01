using System.Security.Claims;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;

// Course reviews: a student rates a course, and anyone reads its latest reviews.
// The reviews live in Cosmos DB, partitioned by course, with the student's id as each review's id.
public static class ReviewEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapPut("/api/my/courses/{courseId}/review", PutReviewAsync)
            .RequireAuthorization("Student");

        app.MapGet("/api/courses/{courseId}/reviews", GetReviewsAsync)
            .AllowAnonymous();
    }

    // Saves the signed-in student's review of a course. A second review from the same student replaces the first.
    private static async Task<IResult> PutReviewAsync(
        int courseId,
        ReviewRequest request,
        ClaimsPrincipal user,
        LearningDbContext db,
        CosmosClient cosmosClient,
        StudentDirectory students,
        CancellationToken cancellationToken)
    {
        var student = await students.ResolveAsync(user, cancellationToken);

        var enrolled = await db.Enrollments.AnyAsync(
            enrollment => enrollment.StudentId == student.Id
                && enrollment.CourseId == courseId
                && enrollment.Status == EnrollmentStatus.Confirmed,
            cancellationToken);
        if (!enrolled)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        if (request.Rating < 1 || request.Rating > 5)
        {
            return Results.Problem(detail: "A rating is from one to five stars.", statusCode: 400);
        }

        var review = new Review(student.Id.ToString(), courseId, request.Rating, request.Comment, DateTime.UtcNow);

        // An upsert creates the item when its id is new, and replaces it when it already exists.
        var container = cosmosClient.GetContainer("learning", "reviews");
        await container.UpsertItemAsync(review, new PartitionKey(courseId), cancellationToken: cancellationToken);

        return Results.NoContent();
    }

    // The course's 20 latest reviews, newest first, from its own partition only.
    private static async Task<IResult> GetReviewsAsync(
        int courseId,
        CosmosClient cosmosClient,
        CancellationToken cancellationToken)
    {
        var container = cosmosClient.GetContainer("learning", "reviews");
        var query = new QueryDefinition("SELECT TOP 20 * FROM c ORDER BY c.createdAt DESC");
        var options = new QueryRequestOptions { PartitionKey = new PartitionKey(courseId) };

        var reviews = new List<Review>();
        using var iterator = container.GetItemQueryIterator<Review>(query, requestOptions: options);
        while (iterator.HasMoreResults)
        {
            reviews.AddRange(await iterator.ReadNextAsync(cancellationToken));
        }

        return Results.Ok(reviews);
    }
}
