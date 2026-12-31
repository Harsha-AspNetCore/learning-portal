// One Idempotency-Key that a student's client sent with a request, and the response that the API saved for it.
// StudentId and Key together are the primary key, so two students can never clash.
public class IdempotencyRecord
{
    public int StudentId { get; set; }

    public string Key { get; set; } = "";

    // A fingerprint of the request body, to catch a key that's reused for a different request.
    public string RequestHash { get; set; } = "";

    // Null while the first request is still in progress.
    public int? StatusCode { get; set; }

    public string? ResponseBody { get; set; }

    public DateTime CreatedAt { get; set; }
}
