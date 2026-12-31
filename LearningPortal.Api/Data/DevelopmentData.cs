using Microsoft.EntityFrameworkCore;

// Development only. The migration adds the six courses; this class adds the students on our machines:
// Ethan Johnson as student 1, with the test user's object ID, fifty sample students,
// and one enrollment of Olivia Smith's that got stuck at Pending.
// Every start also resets Ethan's enrollments and idempotency keys, so each demonstration begins from the same state.
public static class DevelopmentData
{
    // The object ID that the kit's test user, Ethan, carries in its oid claim.
    public const string EthanObjectId = "00000000-0000-0000-0000-000000000001";

    public static async Task SeedAsync(LearningDbContext db, ILogger logger)
    {
        if (!await db.Students.AnyAsync())
        {
            db.Students.Add(new Student
            {
                Name = "Ethan Johnson",
                Email = "ethan.johnson@example.com",
                ObjectId = EthanObjectId
            });
            await db.SaveChangesAsync();

            foreach (var name in SampleData.SampleStudentNames)
            {
                db.Students.Add(new Student
                {
                    Name = name,
                    Email = name.ToLowerInvariant().Replace(' ', '.') + "@example.com"
                });
            }
            await db.SaveChangesAsync();

            // One enrollment that got stuck at Pending a few hours ago, for the admins' resend.
            db.Enrollments.Add(new Enrollment
            {
                StudentId = 2,
                CourseId = 3,
                Status = EnrollmentStatus.Pending,
                CreatedAt = DateTime.UtcNow.AddHours(-3)
            });
            await db.SaveChangesAsync();

            logger.LogInformation(
                "Added Ethan Johnson as student 1, and {Count} sample students",
                SampleData.SampleStudentNames.Length);
        }

        await db.Enrollments
            .Where(enrollment => enrollment.StudentId == 1)
            .ExecuteDeleteAsync();

        await db.IdempotencyRecords
            .Where(record => record.StudentId == 1)
            .ExecuteDeleteAsync();
    }
}
