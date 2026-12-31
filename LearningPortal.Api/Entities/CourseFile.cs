// One registered file of a course, such as a lesson video or a PDF outline.
// The function app registers it from the blob's event, after the browser has uploaded it to the course-files container.
public class CourseFile
{
    public int Id { get; set; }

    public int CourseId { get; set; }

    // The blob's full name: {courseId}/{guid}/{safe file name}.
    public string BlobName { get; set; } = "";

    public string FileName { get; set; } = "";

    public string ContentType { get; set; } = "";

    public long SizeBytes { get; set; }

    public DateTime RegisteredAt { get; set; }
}
