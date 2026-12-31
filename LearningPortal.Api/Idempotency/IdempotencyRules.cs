using System.Security.Cryptography;
using System.Text.Json;

// The rules of Section 28's idempotency keys, in one place, so that the tests can check them.
public static class IdempotencyRules
{
    // A fingerprint of the request body, to catch a key that's reused for a different request.
    public static string ComputeHash<T>(T request)
    {
        return Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request)));
    }

    // What to do with a request, given the record that its key already has, if any.
    public static IdempotencyOutcome Decide(IdempotencyRecord? existing, string requestHash)
    {
        if (existing is null)
        {
            return IdempotencyOutcome.New;
        }

        if (existing.RequestHash != requestHash)
        {
            return IdempotencyOutcome.DifferentRequest;
        }

        if (existing.StatusCode is null)
        {
            return IdempotencyOutcome.InProgress;
        }

        return IdempotencyOutcome.Replay;
    }
}

public enum IdempotencyOutcome
{
    // The first request with this key: do the work.
    New,

    // The same key with a different body: 422.
    DifferentRequest,

    // The first request with this key is still running: 409.
    InProgress,

    // The first request has finished: send its saved response again.
    Replay
}
