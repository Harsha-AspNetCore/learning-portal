// The payment provider's API, as a typed HttpClient. On our machines, it's the kit's LearningPortal.PaymentSandbox,
// at the address in Payments:BaseUrl.
public class PaymentsClient(HttpClient httpClient)
{
    // Charges a student for a course. A failed charge throws an HttpRequestException.
    public async Task<ChargeResponse> ChargeAsync(ChargeRequest charge, string idempotencyKey, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/charges");
        request.Content = JsonContent.Create(charge);
        request.Headers.Add("Idempotency-Key", idempotencyKey);

        var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<ChargeResponse>(cancellationToken);
        return created!;
    }
}

public record ChargeRequest(int StudentId, int CourseId, int AmountCents);

public record ChargeResponse(string Id, int StudentId, int CourseId, int AmountCents, DateTime ChargedAt);
