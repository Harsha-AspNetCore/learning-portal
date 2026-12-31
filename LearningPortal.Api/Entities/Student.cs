public class Student
{
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public string Email { get; set; } = "";

    // The student's object ID in the students' tenant, from the oid claim of their token.
    // The kit's test user, Ethan, has a fixed one on our machines.
    public string? ObjectId { get; set; }
}
