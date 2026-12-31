using Microsoft.EntityFrameworkCore;

// Once a minute, deletes the idempotency records older than 24 hours, so a key works for one day,
// and the records still in progress after one minute, because the request that created them has crashed.
public class IdempotencyRecordCleanup(IServiceScopeFactory scopeFactory, ILogger<IdempotencyRecordCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await DeleteOldRecordsAsync(stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Old idempotency records couldn't be deleted");
            }
        }
    }

    private async Task DeleteOldRecordsAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();

        var now = DateTime.UtcNow;
        var expired = now.AddHours(-24);
        var abandoned = now.AddMinutes(-1);

        var deleted = await db.IdempotencyRecords
            .Where(record => record.CreatedAt < expired || (record.StatusCode == null && record.CreatedAt < abandoned))
            .ExecuteDeleteAsync(cancellationToken);

        if (deleted > 0)
        {
            logger.LogInformation("Deleted {Count} old idempotency records", deleted);
        }
    }
}
