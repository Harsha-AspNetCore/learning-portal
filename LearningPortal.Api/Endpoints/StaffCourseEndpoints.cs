using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.EntityFrameworkCore;

// The instructors' area: every course, drafts included, editing, publishing, and the upload link for course files.
public static class StaffCourseEndpoints
{
    public static void Map(WebApplication app)
    {
        var courses = app.MapGroup("/api/staff/courses")
            .RequireAuthorization("Instructor");
        courses.MapGet("", ListAsync);
        courses.MapPut("/{courseId}", UpdateAsync);
        courses.MapPost("/{courseId}/publish", PublishAsync);
        courses.MapPost("/{courseId}/unpublish", UnpublishAsync);
        courses.MapPost("/{courseId}/files/upload-url", CreateUploadUrlAsync);
    }

    private static async Task<IResult> ListAsync(LearningDbContext db, CancellationToken cancellationToken)
    {
        var courses = await db.Courses
            .OrderBy(course => course.Id)
            .Select(course => new StaffCourseResponse(
                course.Id,
                course.Title,
                course.Summary,
                course.Status.ToString(),
                course.Seats,
                course.Lessons.Count))
            .ToListAsync(cancellationToken);

        return Results.Ok(courses);
    }

    private static async Task<IResult> UpdateAsync(
        int courseId,
        UpdateCourseRequest request,
        LearningDbContext db,
        CatalogCache catalogCache,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || request.Title.Length > 100 || request.Summary.Length > 400 || request.Seats < 1)
        {
            return Results.Problem(detail: "Check the title, the summary and the seats.", statusCode: 400);
        }

        var course = await db.Courses.FindAsync([courseId], cancellationToken);
        if (course is null)
        {
            return Results.NotFound();
        }

        course.Title = request.Title.Trim();
        course.Summary = request.Summary.Trim();
        course.Seats = request.Seats;
        await db.SaveChangesAsync(cancellationToken);
        await catalogCache.InvalidateAsync(cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> PublishAsync(int courseId, LearningDbContext db, CatalogCache catalogCache, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([courseId], cancellationToken);
        if (course is null)
        {
            return Results.NotFound();
        }

        course.Status = CourseStatus.Published;
        await db.SaveChangesAsync(cancellationToken);
        await catalogCache.InvalidateAsync(cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> UnpublishAsync(int courseId, LearningDbContext db, CatalogCache catalogCache, CancellationToken cancellationToken)
    {
        var course = await db.Courses.FindAsync([courseId], cancellationToken);
        if (course is null)
        {
            return Results.NotFound();
        }

        course.Status = CourseStatus.Draft;
        await db.SaveChangesAsync(cancellationToken);
        await catalogCache.InvalidateAsync(cancellationToken);

        return Results.NoContent();
    }

    // The link that lets the instructor's browser upload one file straight to Blob Storage.
    private static async Task<IResult> CreateUploadUrlAsync(
        int courseId,
        UploadRequest request,
        BlobServiceClient blobServiceClient,
        CancellationToken cancellationToken)
    {
        if (CourseFileRules.Validate(request) is string problem)
        {
            return Results.Problem(detail: problem, statusCode: 400);
        }

        // From the name alone, the function knows the course and the original file name.
        var blobName = $"{courseId}/{Guid.NewGuid()}/{CourseFileRules.SafeName(request.FileName)}";

        // Long enough for a two gigabyte video on a slow connection.
        var expiresOn = DateTimeOffset.UtcNow.AddMinutes(30);

        var keyOptions = new BlobGetUserDelegationKeyOptions(expiresOn);
        var key = await blobServiceClient.GetUserDelegationKeyAsync(keyOptions, cancellationToken);

        var sasBuilder = new BlobSasBuilder(BlobSasPermissions.Create | BlobSasPermissions.Write, expiresOn)
        {
            BlobContainerName = "course-files",
            BlobName = blobName,
            Resource = "b",
            Protocol = SasProtocol.Https
        };

        var blob = blobServiceClient
            .GetBlobContainerClient("course-files")
            .GetBlobClient(blobName);

        var uploadUrl = blob.GenerateUserDelegationSasUri(sasBuilder, key.Value);

        return Results.Ok(new { uploadUrl, blobName, expiresOn });
    }
}

public record StaffCourseResponse(int Id, string Title, string Summary, string Status, int Seats, int LessonCount);

public record UpdateCourseRequest(string Title, string Summary, int Seats);
