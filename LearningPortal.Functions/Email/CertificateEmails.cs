using System.Globalization;
using System.Net;

// The emails about certificates.
public static class CertificateEmails
{
    // The certificate email, with its short-lived download link.
    public static EmailMessage Ready(Student student, Course course, Uri downloadLink, DateTimeOffset expiresOn)
    {
        var name = WebUtility.HtmlEncode(student.Name);
        var title = WebUtility.HtmlEncode(course.Title);
        var link = WebUtility.HtmlEncode(downloadLink.ToString());
        var until = expiresOn.ToString("dddd, MMMM d 'at' h:mm tt 'UTC'", CultureInfo.InvariantCulture);

        var body = $"""
            <p>Hi {name},</p>
            <p>Congratulations on completing <strong>{title}</strong>.</p>
            <p><a href="{link}">Download your certificate</a>. The link works until {until}.</p>
            <p>Happy learning,<br>Learning Portal</p>
            """;

        return new EmailMessage(student.Email, $"Your certificate for {course.Title}", body);
    }
}
