using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Diagnostics.HealthChecks;

// Healthy when the API can reach its namespace and peek at the enrollments queue.
// Peeking doesn't lock or remove a message.
public class ServiceBusHealthCheck(ServiceBusClient client, IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var receiver = client.CreateReceiver(configuration["Enrollments:QueueName"]);
            await receiver.PeekMessageAsync(cancellationToken: cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Service Bus can't be reached.", exception);
        }
    }
}
