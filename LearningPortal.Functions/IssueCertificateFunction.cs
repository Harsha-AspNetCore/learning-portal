using System.Text.Json;
using Azure.Messaging.ServiceBus;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.Azure.Functions.Worker;
using Microsoft.EntityFrameworkCore;

// Creates a student's certificate PDF, keeps it in the certificates container, and emails a link that works for two days.
public sealed class IssueCertificateFunction(
    LearningDbContext db,
    BlobServiceClient blobServiceClient,
    IEmailNotifier notifier,
    ILogger<IssueCertificateFunction> logger)
{
    [Function("IssueCertificate")]
    public async Task RunAsync(
        [ServiceBusTrigger("certificate-requests", Connection = "ServiceBus", AutoCompleteMessages = false)] ServiceBusReceivedMessage message,
        ServiceBusMessageActions messageActions,
        CancellationToken cancellationToken)
    {
        var request = message.Body.ToObjectFromJson<CertificateRequested>(JsonSerializerOptions.Web)!;

        var enrollment = await db.Enrollments
            .Include(enrollment => enrollment.Student)
            .Include(enrollment => enrollment.Course)
            .FirstOrDefaultAsync(enrollment => enrollment.Id == request.EnrollmentId, cancellationToken);

        if (enrollment is null)
        {
            await messageActions.DeadLetterMessageAsync(
                message,
                deadLetterReason: "EnrollmentNotFound",
                deadLetterErrorDescription: $"Enrollment {request.EnrollmentId} doesn't exist.",
                cancellationToken: cancellationToken);
            return;
        }

        // One certificate email for each enrollment, even if the message is delivered twice.
        if (enrollment.CertificateSentAt is not null)
        {
            logger.LogInformation("The certificate for enrollment {EnrollmentId} was already sent", enrollment.Id);
            await messageActions.CompleteMessageAsync(message, cancellationToken);
            return;
        }

        var pdf = CertificatePdf.Create(enrollment.Student.Name, enrollment.Course.Title, enrollment.CompletedAt!.Value);

        // A retry after the upload simply writes the same PDF again.
        var container = blobServiceClient.GetBlobContainerClient("certificates");
        var blob = container.GetBlobClient($"{enrollment.Id}.pdf");
        await blob.UploadAsync(
            BinaryData.FromBytes(pdf),
            new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = "application/pdf" }
            },
            cancellationToken);

        // A read-only link to this one blob, for two days. An email can be forwarded, so the link lives briefly.
        var expiresOn = DateTimeOffset.UtcNow.AddDays(2);
        var key = await blobServiceClient.GetUserDelegationKeyAsync(new BlobGetUserDelegationKeyOptions(expiresOn), cancellationToken);

        var sasBuilder = new BlobSasBuilder(BlobSasPermissions.Read, expiresOn)
        {
            BlobContainerName = container.Name,
            BlobName = blob.Name,
            Resource = "b",
            Protocol = SasProtocol.Https,
            // Storage sends this as the Content-Disposition header, so the browser downloads certificate.pdf.
            ContentDisposition = "attachment; filename=certificate.pdf"
        };

        var link = blob.GenerateUserDelegationSasUri(sasBuilder, key.Value);

        // The same claim as ProcessEnrollment's: one UPDATE decides which invocation sends the email.
        var claimed = await db.Enrollments
            .Where(other => other.Id == enrollment.Id && other.CertificateSentAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(other => other.CertificateSentAt, DateTime.UtcNow), cancellationToken);

        if (claimed == 0)
        {
            logger.LogInformation("The certificate email for enrollment {EnrollmentId} was already claimed", enrollment.Id);
            await messageActions.CompleteMessageAsync(message, cancellationToken);
            return;
        }

        try
        {
            var email = CertificateEmails.Ready(enrollment.Student, enrollment.Course, link, expiresOn);
            await notifier.SendAsync(email, cancellationToken);
        }
        catch
        {
            // Undo the claim, so that Service Bus delivers the message again, and the email is tried again.
            await db.Enrollments
                .Where(other => other.Id == enrollment.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(other => other.CertificateSentAt, (DateTime?)null), CancellationToken.None);
            throw;
        }

        await messageActions.CompleteMessageAsync(message, cancellationToken);
    }
}
