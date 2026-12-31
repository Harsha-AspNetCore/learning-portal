using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

// A student's progress through a course: which lessons are complete, and when the whole course was completed.
public static class ProgressEndpoints
{
    public static void Map(WebApplication app)
    {
        var myCourses = app.MapGroup("/api/my/courses")
            .RequireAuthorization("Student");
        myCourses.MapGet("/{courseId}/progress", GetProgressAsync);
        myCourses.MapPost("/{courseId}/lessons/{lessonId}/complete", CompleteLessonAsync);
    }

    private static async Task<IResult> GetProgressAsync(
        int courseId,
        ClaimsPrincipal user,
        StudentDirectory students,
        LearningDbContext db,
        CancellationToken cancellationToken)
    {
        var student = await students.ResolveAsync(user, cancellationToken);
        var enrollment = await FindConfirmedAsync(db, student.Id, courseId, cancellationToken);
        if (enrollment is null)
        {
            return Results.Ok(new ProgressResponse(false, [], null));
        }

        var completedLessonIds = await CompletedLessonIdsAsync(db, enrollment.Id, cancellationToken);
        return Results.Ok(new ProgressResponse(true, completedLessonIds, enrollment.CompletedAt));
    }

    // Marks one lesson as complete. When the last lesson is complete, the enrollment gets its CompletedAt.
    private static async Task<IResult> CompleteLessonAsync(
        int courseId,
        int lessonId,
        ClaimsPrincipal user,
        StudentDirectory students,
        LearningDbContext db,
        CancellationToken cancellationToken)
    {
        var student = await students.ResolveAsync(user, cancellationToken);
        var enrollment = await FindConfirmedAsync(db, student.Id, courseId, cancellationToken);
        if (enrollment is null)
        {
            return Results.Problem(detail: "Only a confirmed enrollment can complete lessons.", statusCode: 403);
        }

        var lessonIds = await db.Lessons
            .Where(lesson => lesson.CourseId == courseId)
            .Select(lesson => lesson.Id)
            .ToListAsync(cancellationToken);
        if (!lessonIds.Contains(lessonId))
        {
            return Results.NotFound();
        }

        var completedLessonIds = await CompletedLessonIdsAsync(db, enrollment.Id, cancellationToken);
        if (!completedLessonIds.Contains(lessonId))
        {
            db.LessonProgress.Add(new LessonProgress
            {
                EnrollmentId = enrollment.Id,
                LessonId = lessonId,
                CompletedAt = DateTime.UtcNow
            });
            completedLessonIds.Add(lessonId);
        }

        if (enrollment.CompletedAt is null && lessonIds.All(completedLessonIds.Contains))
        {
            enrollment.CompletedAt = DateTime.UtcNow;

            // The certificate comes from a function: the same save writes the progress and this outbox row.
            db.OutboxMessages.Add(new OutboxMessage
            {
                Type = nameof(CertificateRequested),
                Body = JsonSerializer.Serialize(new CertificateRequested(enrollment.Id)),
                CreatedAt = DateTime.UtcNow,
                TraceParent = Activity.Current?.Id
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new ProgressResponse(true, completedLessonIds, enrollment.CompletedAt));
    }

    private static Task<Enrollment?> FindConfirmedAsync(LearningDbContext db, int studentId, int courseId, CancellationToken cancellationToken)
    {
        return db.Enrollments.FirstOrDefaultAsync(
            enrollment => enrollment.StudentId == studentId
                && enrollment.CourseId == courseId
                && enrollment.Status == EnrollmentStatus.Confirmed,
            cancellationToken);
    }

    private static Task<List<int>> CompletedLessonIdsAsync(LearningDbContext db, int enrollmentId, CancellationToken cancellationToken)
    {
        return db.LessonProgress
            .Where(progress => progress.EnrollmentId == enrollmentId)
            .Select(progress => progress.LessonId)
            .ToListAsync(cancellationToken);
    }
}

public record ProgressResponse(bool Enrolled, List<int> CompletedLessonIds, DateTime? CompletedAt);
