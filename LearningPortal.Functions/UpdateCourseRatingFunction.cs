using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;

// Keeps each course's average rating and review count up to date, from the reviews' change feed.
// It works the average out again from the course's reviews, so a repeated change, or a replay, changes nothing.
public sealed class UpdateCourseRatingFunction(
    LearningDbContext db,
    CosmosClient cosmosClient,
    ILogger<UpdateCourseRatingFunction> logger)
{
    [Function("UpdateCourseRating")]
    public async Task RunAsync(
        [CosmosDBTrigger("learning", "reviews", Connection = "ReviewsCosmos", LeaseContainerName = "leases", StartFromBeginning = true)] IReadOnlyList<Review> changes,
        CancellationToken cancellationToken)
    {
        var container = cosmosClient.GetContainer("learning", "reviews");

        // One batch can hold several changes for the same course, and one recalculation per course is enough.
        foreach (var courseId in changes.Select(change => change.CourseId).Distinct())
        {
            var query = new QueryDefinition("SELECT COUNT(1) AS count, AVG(c.rating) AS average FROM c");
            var options = new QueryRequestOptions { PartitionKey = new PartitionKey(courseId) };

            using var iterator = container.GetItemQueryIterator<RatingSummary>(query, requestOptions: options);
            var summary = (await iterator.ReadNextAsync(cancellationToken)).First();

            await db.Courses
                .Where(course => course.Id == courseId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(course => course.AverageRating, Math.Round(summary.Average, 1))
                    .SetProperty(course => course.ReviewCount, summary.Count),
                    cancellationToken);

            logger.LogInformation(
                "Course {CourseId} now has an average of {Average}, from {Count} reviews",
                courseId,
                Math.Round(summary.Average, 1),
                summary.Count);
        }
    }
}

// The one result of the query: the number of reviews and their average.
public record RatingSummary(int Count, double Average);
