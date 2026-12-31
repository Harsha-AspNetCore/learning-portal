// One lesson that a student has completed, in one enrollment.
public class LessonProgress
{
    public int Id { get; set; }

    public int EnrollmentId { get; set; }

    public int LessonId { get; set; }

    public DateTime CompletedAt { get; set; }
}
