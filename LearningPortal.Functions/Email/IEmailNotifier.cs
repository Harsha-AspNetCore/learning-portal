// The app's own email interface, from Section 16: the app depends on this, never on a provider.
public sealed record EmailMessage(string To, string Subject, string HtmlBody);

public interface IEmailNotifier
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
