using System.Text.Json;
using Azure.Messaging.ServiceBus;

// Sends enrollment messages to the queue named by Enrollments:QueueName, with the shared ServiceBusClient.
public class EnrollmentMessages
{
    private readonly ServiceBusSender sender;
    private readonly string queueName;
    private readonly ILogger logger;

    public EnrollmentMessages(ServiceBusClient client, IConfiguration configuration, ILoggerFactory loggerFactory)
    {
        queueName = configuration["Enrollments:QueueName"]!;
        sender = client.CreateSender(queueName);
        logger = loggerFactory.CreateLogger("LearningPortal.Enrollments");
    }

    public async Task SendRequestedAsync(int enrollmentId, CancellationToken cancellationToken)
    {
        var body = BinaryData.FromObjectAsJson(new EnrollmentRequested(enrollmentId), JsonSerializerOptions.Web);

        var message = new ServiceBusMessage(body)
        {
            ContentType = "application/json",
            Subject = nameof(EnrollmentRequested)
        };

        await sender.SendMessageAsync(message, cancellationToken);

        logger.LogInformation("Message sent to queue {QueueName}", queueName);
    }
}
