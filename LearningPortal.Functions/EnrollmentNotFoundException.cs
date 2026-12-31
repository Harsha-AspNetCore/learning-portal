// Thrown when a message names an enrollment that isn't in the database.
// The host then abandons the message, and Service Bus delivers it again, up to the queue's maximum delivery count.
public class EnrollmentNotFoundException(int enrollmentId)
    : Exception($"Enrollment {enrollmentId} doesn't exist.")
{
    public int EnrollmentId { get; } = enrollmentId;
}
