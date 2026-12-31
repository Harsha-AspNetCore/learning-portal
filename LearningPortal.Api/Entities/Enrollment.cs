public class Enrollment
{
    public int Id { get; set; }

    public int StudentId { get; set; }

    public Student Student { get; set; } = null!;

    public int CourseId { get; set; }

    public Course Course { get; set; } = null!;

    public EnrollmentStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }

    // When the confirmation email was sent. Null until then.
    public DateTime? ConfirmationSentAt { get; set; }

    // When the student completed the course's last lesson. Null until then.
    public DateTime? CompletedAt { get; set; }

    // When the certificate email was sent. Null until then.
    public DateTime? CertificateSentAt { get; set; }
}

public enum EnrollmentStatus
{
    Pending,
    Confirmed,
    Waitlisted
}
