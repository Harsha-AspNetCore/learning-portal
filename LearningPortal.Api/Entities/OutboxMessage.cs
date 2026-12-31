// A message that waits in the database until it's sent to Service Bus, as in Section 15.
// A row with no SentAt is still waiting.
public class OutboxMessage
{
    public Guid Id { get; set; }

    // The message's type, such as EnrollmentRequested.
    public string Type { get; set; } = "";

    // The message itself, as JSON.
    public string Body { get; set; } = "";

    public DateTime CreatedAt { get; set; }

    public DateTime? SentAt { get; set; }

    // The trace context of the request that wrote the row, in the traceparent format.
    public string? TraceParent { get; set; }
}
