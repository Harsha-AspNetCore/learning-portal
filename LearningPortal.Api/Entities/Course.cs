public class Course
{
    public int Id { get; set; }

    public string Title { get; set; } = "";

    public string Summary { get; set; } = "";

    // A draft course can be saved before an instructor is assigned, so the key is nullable.
    public int? InstructorId { get; set; }

    public Instructor? Instructor { get; set; }

    // Only a Published course appears in the catalog. A Draft is visible to the staff only.
    public CourseStatus Status { get; set; }

    public int Seats { get; set; }

    // The price in cents; 0 means the course is free. Nothing is charged while Payments:Enabled is false.
    public int PriceCents { get; set; }

    // Kept up to date by the function app, from the reviews' change feed. Null until the first review.
    public double? AverageRating { get; set; }

    public int ReviewCount { get; set; }

    public List<Lesson> Lessons { get; set; } = [];
}

public enum CourseStatus
{
    Draft,
    Published
}
