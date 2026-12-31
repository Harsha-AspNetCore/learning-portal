using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

// The admins' area: the enrollments still waiting at Pending, and a resend for a stuck one.
public static class StaffEnrollmentEndpoints
{
    public static void Map(WebApplication app)
    {
        var enrollments = app.MapGroup("/api/staff/enrollments")
            .RequireAuthorization("Admin");
        enrollments.MapGet("", ListPendingAsync);
        enrollments.MapPost("/{id}/resend", ResendAsync);
    }

    private static async Task<IResult> ListPendingAsync(LearningDbContext db, CancellationToken cancellationToken)
    {
        var pending = await db.Enrollments
            .Where(enrollment => enrollment.Status == EnrollmentStatus.Pending)
            .OrderBy(enrollment => enrollment.CreatedAt)
            .Select(enrollment => new PendingEnrollmentResponse(
                enrollment.Id,
                enrollment.Student.Name,
                enrollment.Course.Title,
                enrollment.CreatedAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(pending);
    }

    // For support cases: asks the function app again to confirm an enrollment.
    private static async Task<IResult> ResendAsync(
        int id,
        LearningDbContext db,
        CancellationToken cancellationToken)
    {
        var enrollment = await db.Enrollments.FindAsync([id], cancellationToken);
        if (enrollment is null)
        {
            return Results.NotFound(new EnrollmentProblem("This enrollment doesn't exist."));
        }

        db.OutboxMessages.Add(new OutboxMessage
        {
            Type = nameof(EnrollmentRequested),
            Body = JsonSerializer.Serialize(new EnrollmentRequested(enrollment.Id)),
            CreatedAt = DateTime.UtcNow,
            TraceParent = Activity.Current?.Id
        });
        await db.SaveChangesAsync(cancellationToken);

        return Results.Accepted();
    }
}

public record PendingEnrollmentResponse(int Id, string StudentName, string CourseTitle, DateTime CreatedAt);
