using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

// Finds the Student row of a signed-in student, by the object ID in their token.
// On a student's first sign-in, it creates the row, with the name and the email from the token.
public sealed class StudentDirectory(LearningDbContext db, ILogger<StudentDirectory> logger)
{
    public async Task<Student> ResolveAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var objectId = UserClaims.ObjectId(user)
            ?? throw new InvalidOperationException("The token has no object ID (oid) claim.");

        var student = await db.Students.FirstOrDefaultAsync(s => s.ObjectId == objectId, cancellationToken);
        if (student is not null)
        {
            return student;
        }

        student = new Student
        {
            ObjectId = objectId,
            Name = UserClaims.Name(user) ?? "New student",
            Email = UserClaims.Email(user) ?? ""
        };
        db.Students.Add(student);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Student {StudentId} signed in for the first time", student.Id);
        return student;
    }
}
