using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Polly.CircuitBreaker;
using Polly.Timeout;

public static class EnrollmentEndpoints
{
    public static void Map(WebApplication app)
    {
        var enrollments = app.MapGroup("/api/enrollments")
            .RequireAuthorization("Student");
        enrollments.MapPost("", CreateAsync);

        var myEnrollments = app.MapGroup("/api/my/enrollments")
            .RequireAuthorization("Student");
        myEnrollments.MapGet("", ListMineAsync);
    }

    // Saves a Pending enrollment, then asks the function app to confirm it, through the enrollments queue.
    private static async Task<IResult> CreateAsync(
        CreateEnrollmentRequest request,
        [FromHeader(Name = "Idempotency-Key")]
        string? idempotencyKey,
        HttpContext http,
        ClaimsPrincipal user,
        StudentDirectory students,
        LearningDbContext db,
        PaymentsClient payments,
        IConfiguration configuration,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 64)
        {
            return Results.Problem(
                detail: "Send an Idempotency-Key header, with up to 64 characters.",
                statusCode: 400);
        }

        // The student comes from the token that Microsoft signed, and not from the request's body.
        var student = await students.ResolveAsync(user, cancellationToken);

        var requestHash = IdempotencyRules.ComputeHash(request);

        var existing = await db.IdempotencyRecords.FirstOrDefaultAsync(
            record => record.StudentId == student.Id && record.Key == idempotencyKey,
            cancellationToken);

        switch (IdempotencyRules.Decide(existing, requestHash))
        {
            case IdempotencyOutcome.DifferentRequest:
                return Results.Problem(
                    detail: "This Idempotency-Key was used with a different request.",
                    statusCode: 422);

            case IdempotencyOutcome.InProgress:
                return Results.Problem(
                    detail: "This request is still in progress.",
                    statusCode: 409);

            case IdempotencyOutcome.Replay:
                http.Response.Headers["Idempotent-Replayed"] = "true";
                return Results.Content(existing!.ResponseBody, "application/json", statusCode: existing.StatusCode);
        }

        var record = new IdempotencyRecord
        {
            StudentId = student.Id,
            Key = idempotencyKey,
            RequestHash = requestHash,
            CreatedAt = DateTime.UtcNow
        };
        db.IdempotencyRecords.Add(record);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Results.Problem(
                detail: "This request is still in progress.",
                statusCode: 409);
        }

        var logger = loggerFactory.CreateLogger("LearningPortal.Enrollments");

        var course = await db.Courses.FirstOrDefaultAsync(
            course => course.Id == request.CourseId && course.Status == CourseStatus.Published,
            cancellationToken);
        if (course is null)
        {
            return Results.NotFound(new EnrollmentProblem("This course doesn't exist."));
        }

        // Every course is free in the first term: Payments:Enabled is false, so nothing is charged.
        if (configuration.GetValue<bool>("Payments:Enabled") && course.PriceCents > 0)
        {
            try
            {
                var charge = new ChargeRequest(student.Id, course.Id, course.PriceCents);
                await payments.ChargeAsync(charge, idempotencyKey, cancellationToken);
            }
            catch (Exception exception) when (exception is HttpRequestException or BrokenCircuitException or TimeoutRejectedException)
            {
                db.IdempotencyRecords.Remove(record);
                await db.SaveChangesAsync(cancellationToken);

                return Results.Problem(
                    detail: "Payments are unavailable. Please try again in a minute.",
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        }

        var enrollment = new Enrollment
        {
            StudentId = student.Id,
            CourseId = course.Id,
            Status = EnrollmentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        // With hi-lo ids, AddAsync gives the enrollment its id here, ahead of the save.
        await db.Enrollments.AddAsync(enrollment, cancellationToken);

        var outboxMessage = new OutboxMessage
        {
            Type = nameof(EnrollmentRequested),
            Body = JsonSerializer.Serialize(new EnrollmentRequested(enrollment.Id)),
            CreatedAt = DateTime.UtcNow,
            TraceParent = Activity.Current?.Id
        };
        db.OutboxMessages.Add(outboxMessage);

        var response = new EnrollmentResponse(
            enrollment.Id,
            enrollment.CourseId,
            enrollment.Status.ToString());

        record.StatusCode = 201;
        record.ResponseBody = JsonSerializer.Serialize(response, JsonSerializerOptions.Web);

        await db.SaveChangesAsync(cancellationToken);

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["EnrollmentId"] = enrollment.Id,
            ["CourseId"] = course.Id
        });
        Activity.Current?.SetTag("enrollment.id", enrollment.Id);

        logger.LogInformation(
            "Enrollment {EnrollmentId} created for student {StudentId} in course {CourseId}",
            enrollment.Id,
            student.Id,
            course.Id);

        return Results.Created($"/api/my/enrollments/{enrollment.Id}", response);
    }

    // The signed-in student's enrollments, newest first.
    private static async Task<IResult> ListMineAsync(ClaimsPrincipal user, LearningDbContext db, CancellationToken cancellationToken)
    {
        var objectId = UserClaims.ObjectId(user);
        if (objectId is null)
        {
            return Results.Ok(new List<MyEnrollmentResponse>());
        }

        var enrollments = await db.Enrollments
            .Where(enrollment => enrollment.Student.ObjectId == objectId)
            .OrderByDescending(enrollment => enrollment.CreatedAt)
            .Select(enrollment => new MyEnrollmentResponse(
                enrollment.Id,
                enrollment.CourseId,
                enrollment.Course.Title,
                enrollment.Status.ToString(),
                enrollment.CreatedAt,
                enrollment.CompletedAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(enrollments);
    }
}

public record CreateEnrollmentRequest(int StudentId, int CourseId);

public record EnrollmentResponse(int Id, int CourseId, string Status);

public record MyEnrollmentResponse(int Id, int CourseId, string CourseTitle, string Status, DateTime CreatedAt, DateTime? CompletedAt);

public record EnrollmentProblem(string Message);
