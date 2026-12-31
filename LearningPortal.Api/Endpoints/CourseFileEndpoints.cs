using Microsoft.EntityFrameworkCore;

// The registered files of a course. A file is listed here only after the function app has registered it, from its blob's event.
public static class CourseFileEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/courses/{courseId}/files", ListFilesAsync);
    }

    private static async Task<IResult> ListFilesAsync(int courseId, LearningDbContext db, CancellationToken cancellationToken)
    {
        var files = await db.CourseFiles
            .Where(file => file.CourseId == courseId)
            .OrderBy(file => file.RegisteredAt)
            .Select(file => new CourseFileResponse(file.Id, file.BlobName, file.FileName, file.ContentType, file.SizeBytes, file.RegisteredAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(files);
    }
}

public record CourseFileResponse(int Id, string BlobName, string FileName, string ContentType, long SizeBytes, DateTime RegisteredAt);
