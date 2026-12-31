// The Idempotency-Key rules from Section 28.
public class IdempotencyRulesTests
{
    private record EnrollRequest(int CourseId);

    private static readonly EnrollRequest Request = new(CourseId: 3);

    [Fact]
    public void A_new_key_does_the_work()
    {
        var hash = IdempotencyRules.ComputeHash(Request);

        Assert.Equal(IdempotencyOutcome.New, IdempotencyRules.Decide(null, hash));
    }

    [Fact]
    public void A_finished_key_replays_the_saved_response()
    {
        var hash = IdempotencyRules.ComputeHash(Request);
        var record = new IdempotencyRecord { RequestHash = hash, StatusCode = 201, ResponseBody = "{}" };

        Assert.Equal(IdempotencyOutcome.Replay, IdempotencyRules.Decide(record, hash));
    }

    [Fact]
    public void A_key_still_in_progress_is_a_conflict()
    {
        var hash = IdempotencyRules.ComputeHash(Request);
        var record = new IdempotencyRecord { RequestHash = hash, StatusCode = null };

        Assert.Equal(IdempotencyOutcome.InProgress, IdempotencyRules.Decide(record, hash));
    }

    [Fact]
    public void A_key_reused_for_another_course_is_rejected()
    {
        var record = new IdempotencyRecord { RequestHash = IdempotencyRules.ComputeHash(Request), StatusCode = 201 };
        var otherHash = IdempotencyRules.ComputeHash(Request with { CourseId = 4 });

        Assert.Equal(IdempotencyOutcome.DifferentRequest, IdempotencyRules.Decide(record, otherHash));
    }

    [Fact]
    public void The_same_request_always_has_the_same_hash()
    {
        Assert.Equal(IdempotencyRules.ComputeHash(Request), IdempotencyRules.ComputeHash(new EnrollRequest(3)));
    }
}
