using System.Diagnostics;
using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;

// Confirms or waitlists each enrollment that the API sends to the enrollments queue.
public class ProcessEnrollmentFunction(LearningDbContext db, IEmailNotifier notifier, ILogger<ProcessEnrollmentFunction> logger)
{
    [Function("ProcessEnrollment")]
    public async Task RunAsync(
        [ServiceBusTrigger("enrollments", Connection = "ServiceBus")] ServiceBusReceivedMessage message,
        CancellationToken cancellationToken)
    {
        var request = message.Body.ToObjectFromJson<EnrollmentRequested>(JsonSerializerOptions.Web)!;

        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["EnrollmentId"] = request.EnrollmentId
        });
        Activity.Current?.SetTag("enrollment.id", request.EnrollmentId);

        var enrollment = await db.Enrollments
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .FirstOrDefaultAsync(enrollment => enrollment.Id == request.EnrollmentId, cancellationToken);

        if (enrollment is null)
        {
            throw new EnrollmentNotFoundException(request.EnrollmentId);
        }

        // A Pending enrollment gets its seat, or a place on the waitlist. A repeated message skips this part.
        if (enrollment.Status == EnrollmentStatus.Pending)
        {
            var confirmedSeats = await db.Enrollments.CountAsync(
                other => other.CourseId == enrollment.CourseId && other.Status == EnrollmentStatus.Confirmed,
                cancellationToken);

            enrollment.Status = SeatRules.Decide(enrollment.Course.Seats, confirmedSeats);
            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation("Enrollment {Status} in course {CourseId}", enrollment.Status, enrollment.CourseId);
        }

        // The confirmation email, once. One UPDATE claims it, so the database decides which invocation sends it.
        if (enrollment.Status == EnrollmentStatus.Confirmed)
        {
            var claimed = await db.Enrollments
                .Where(other => other.Id == enrollment.Id && other.ConfirmationSentAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(other => other.ConfirmationSentAt, DateTime.UtcNow), cancellationToken);

            if (claimed == 0)
            {
                logger.LogInformation("The confirmation email for enrollment {EnrollmentId} was already claimed", enrollment.Id);
                return;
            }

            try
            {
                var email = EnrollmentEmails.Confirmed(enrollment.Student, enrollment.Course);

                // Our own span: MailKit's spans would carry no enrollment id, and the distro doesn't listen to them.
                using (var activity = EnrollmentTelemetry.Source.StartActivity("Send confirmation email", ActivityKind.Client))
                {
                    activity?.SetTag("enrollment.id", enrollment.Id);
                    await notifier.SendAsync(email, cancellationToken);
                }
            }
            catch
            {
                // Undo the claim, so that Service Bus delivers the message again, and the email is tried again.
                await db.Enrollments
                    .Where(other => other.Id == enrollment.Id)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(other => other.ConfirmationSentAt, (DateTime?)null), CancellationToken.None);
                throw;
            }
        }
    }
}
