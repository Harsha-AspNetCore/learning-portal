using Microsoft.EntityFrameworkCore;

// The catalog's one query: a page of the published courses, ordered by id, with one SQL query.
public static class CatalogQueries
{
    public static async Task<List<CourseSummary>> GetPublishedPageAsync(
        LearningDbContext db,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        return await db.Courses
            .Where(course => course.Status == CourseStatus.Published)
            .OrderBy(course => course.Id)
            .Skip((Math.Max(page, 1) - 1) * pageSize)
            .Take(pageSize)
            .Select(course => new CourseSummary(
                course.Id,
                course.Title,
                course.Summary,
                course.Instructor != null ? course.Instructor.Name : null,
                course.Lessons.Count,
                course.AverageRating,
                course.ReviewCount))
            .ToListAsync(cancellationToken);
    }
}

// One course in the catalog. Nothing in it changes when someone enrolls, so the whole page can be cached.
public record CourseSummary(int Id, string Title, string Summary, string? InstructorName, int LessonCount, double? AverageRating, int ReviewCount);
