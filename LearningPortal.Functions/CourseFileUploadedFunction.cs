using Azure.Storage.Blobs;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;

// Registers each file that an instructor uploads to the course-files container, from its blob event.
public sealed class CourseFileUploadedFunction(LearningDbContext db, ILogger<CourseFileUploadedFunction> logger)
{
    [Function("CourseFileUploaded")]
    public async Task RunAsync(
        [BlobTrigger("course-files/{name}", Source = BlobTriggerSource.EventGrid, Connection = "CourseStorage")] BlobClient blob,
        string name,
        CancellationToken cancellationToken)
    {
        // The name is {courseId}/{guid}/{safe file name}.
        var parts = name.Split('/');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var courseId))
        {
            logger.LogWarning("Skipped {BlobName}, because it isn't named as a course file", name);
            return;
        }

        // Event Grid delivers at least once, so the same upload can arrive twice.
        if (await db.CourseFiles.AnyAsync(file => file.BlobName == name, cancellationToken))
        {
            return;
        }

        var properties = await blob.GetPropertiesAsync(cancellationToken: cancellationToken);

        // The upload link can't limit the size, so the real size is checked here.
        if (properties.Value.ContentLength > CourseFileRules.MaxBytes)
        {
            await blob.DeleteAsync(cancellationToken: cancellationToken);
            logger.LogWarning("Deleted {BlobName}, because its {Size} bytes are over the limit", name, properties.Value.ContentLength);
            return;
        }

        db.CourseFiles.Add(new CourseFile
        {
            CourseId = courseId,
            BlobName = name,
            FileName = parts[2],
            ContentType = properties.Value.ContentType,
            SizeBytes = properties.Value.ContentLength,
            RegisteredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Registered {BlobName} for course {CourseId}", name, courseId);
    }
}
