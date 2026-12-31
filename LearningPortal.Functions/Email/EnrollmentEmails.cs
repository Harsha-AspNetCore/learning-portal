using System.Net;

// The emails about enrollments.
public static class EnrollmentEmails
{
    // The confirmation email, sent once a student has a seat.
    public static EmailMessage Confirmed(Student student, Course course)
    {
        var name = WebUtility.HtmlEncode(student.Name);
        var title = WebUtility.HtmlEncode(course.Title);

        var body = $"""
            <p>Hi {name},</p>
            <p>You're enrolled in <strong>{title}</strong>. Your seat is confirmed, and you can start with the first lesson today.</p>
            <p>Happy learning,<br>Learning Portal</p>
            """;

        return new EmailMessage(student.Email, $"You're enrolled in {course.Title}", body);
    }
}
