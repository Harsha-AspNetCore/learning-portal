using System.Diagnostics;
using Azure.Messaging.ServiceBus;
using Microsoft.EntityFrameworkCore;

// Sends the outbox rows to Service Bus, in the background, every two seconds.
// A row that can't be sent now simply waits for the next round.
public sealed class OutboxPublisher(
    IServiceScopeFactory scopeFactory,
    ServiceBusClient client,
    IConfiguration configuration,
    ILogger<OutboxPublisher> logger) : BackgroundService
{
    // One sender for each message type, each for its own queue.
    private readonly Dictionary<string, ServiceBusSender> senders = new()
    {
        [nameof(EnrollmentRequested)] = client.CreateSender(configuration["Enrollments:QueueName"]),
        [nameof(CertificateRequested)] = client.CreateSender(configuration["Certificates:QueueName"])
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();

                var rows = await db.OutboxMessages
                    .Where(row => row.SentAt == null)
                    .OrderBy(row => row.CreatedAt)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                foreach (var row in rows)
                {
                    // A type without a queue stays unsent, so that nothing is silently lost.
                    if (!senders.TryGetValue(row.Type, out var sender))
                    {
                        logger.LogError("Outbox row {RowId} has the type {Type}, which has no queue", row.Id, row.Type);
                        continue;
                    }

                    // Continues the trace of the request that wrote the row, even though that request finished long ago.
                    ActivityContext.TryParse(row.TraceParent, null, out var parent);
                    using var activity = EnrollmentTelemetry.Source.StartActivity("Publish enrollment message", ActivityKind.Producer, parent);

                    var message = new ServiceBusMessage(row.Body)
                    {
                        MessageId = row.Id.ToString(),
                        Subject = row.Type,
                        ContentType = "application/json"
                    };

                    await sender.SendMessageAsync(message, stoppingToken);

                    row.SentAt = DateTime.UtcNow;
                    await db.SaveChangesAsync(stoppingToken);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "The outbox couldn't be sent, so its rows wait for the next round");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }
}
