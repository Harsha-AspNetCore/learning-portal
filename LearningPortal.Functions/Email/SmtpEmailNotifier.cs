using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

// Sends email through any SMTP server with MailKit, as in Section 16: Mailpit on our machines, the school's provider in Azure.
public sealed class SmtpEmailNotifier(IOptions<MailOptions> options) : IEmailNotifier
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var mail = options.Value;

        var email = new MimeMessage();
        email.From.Add(MailboxAddress.Parse(mail.From));
        email.To.Add(MailboxAddress.Parse(message.To));
        email.Subject = message.Subject;
        email.Body = new BodyBuilder { HtmlBody = message.HtmlBody }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(mail.Host, mail.Port, SecureSocketOptions.Auto, cancellationToken);

        if (!string.IsNullOrEmpty(mail.UserName))
        {
            await client.AuthenticateAsync(mail.UserName, mail.Password ?? "", cancellationToken);
        }

        await client.SendAsync(email, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
