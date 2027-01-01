using Microsoft.EntityFrameworkCore;

// The public catalog and course pages. Anyone can read them, without signing in.
public static class CourseEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/courses", GetCatalogAsync).AllowAnonymous();
        app.MapGet("/api/courses/{id}", GetCourseAsync).AllowAnonymous();
    }

    // One page of the catalog, from the cache. Catalog:PageSize decides the size of a page.
    private static async Task<IResult> GetCatalogAsync(
        CatalogCache catalogCache,
        CancellationToken cancellationToken,
        int page = 1)
    {
        return Results.Ok(await catalogCache.GetPageAsync(page, cancellationToken));
    }

    // One published course, with its lessons and its free seats. A draft isn't found here.
    private static async Task<IResult> GetCourseAsync(int id, LearningDbContext db, CancellationToken cancellationToken)
    {
        var course = await db.Courses
            .Include(course => course.Instructor)
            .Include(course => course.Lessons)
            .FirstOrDefaultAsync(course => course.Id == id && course.Status == CourseStatus.Published, cancellationToken);

        if (course is null)
        {
            return Results.NotFound();
        }

        var confirmedSeats = await db.Enrollments.CountAsync(
            enrollment => enrollment.CourseId == id && enrollment.Status == EnrollmentStatus.Confirmed,
            cancellationToken);

        var lessons = course.Lessons
            .OrderBy(lesson => lesson.Number)
            .Select(lesson => new LessonResponse(lesson.Id, lesson.Number, lesson.Title, lesson.Minutes))
            .ToList();

        var response = new CourseDetails(
            course.Id,
            course.Title,
            course.Summary,
            course.Instructor?.Name,
            course.Seats,
            Math.Max(course.Seats - confirmedSeats, 0),
            lessons,
            course.AverageRating,
            course.ReviewCount);

        return Results.Ok(response);
    }
}

public record CourseDetails(
    int Id,
    string Title,
    string Summary,
    string? InstructorName,
    int Seats,
    int FreeSeats,
    List<LessonResponse> Lessons,
    double? AverageRating,
    int ReviewCount);

public record LessonResponse(int Id, int Number, string Title, int Minutes);
