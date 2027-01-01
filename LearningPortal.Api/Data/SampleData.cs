// The sample data. The migration adds Dr. Laura Thompson and the six courses with their lessons;
// DevelopmentData adds Ethan Johnson and the fifty sample students, on our machines only.
public static class SampleData
{
    public const int LauraThompsonId = 1;

    // Course 5, Cloud Basics, is still a draft, with no instructor yet, so the catalog shows five courses.
    private static readonly (int Id, string Title, string Summary, int? InstructorId, string[] Lessons)[] CourseList =
    [
        (1, "C# Fundamentals", "Types, methods, classes and collections, from your first program to clean, testable code.", LauraThompsonId,
        [
            "Your first C# program", "Variables and types", "Strings and formatting", "Conditions", "Loops",
            "Methods", "Classes and objects", "Properties", "Records", "Interfaces",
            "Collections", "LINQ basics", "Exceptions", "Async and await", "Unit tests", "Course project"
        ]),
        (2, "ASP.NET Core Web APIs", "Build, validate and document REST APIs with minimal APIs and Swagger.", LauraThompsonId,
        [
            "How a web API works", "Your first minimal API", "Routes and parameters", "Request bodies", "Validation",
            "Status codes and results", "Dependency injection", "Configuration", "Logging", "EF Core with an API",
            "Swagger and OpenAPI", "CORS", "Authentication basics", "Authorization policies", "Middleware",
            "Health checks", "Testing an API", "Course project"
        ]),
        (3, "React with TypeScript", "Components, state and data fetching in a typed React app built with Vite.", LauraThompsonId,
        [
            "Why React and TypeScript", "Your first component", "Props and types", "State", "Events and forms",
            "Lists and keys", "Effects", "Fetching data", "Loading and error states", "Routing",
            "Custom hooks", "Context", "Styling", "Building for production", "Testing components", "Course project"
        ]),
        (4, "SQL for Developers", "Queries, joins and indexes that every application developer needs.", LauraThompsonId,
        [
            "Tables and rows", "SELECT and WHERE", "Joins", "Grouping",
            "INSERT, UPDATE and DELETE", "Transactions", "Indexes", "SQL from C#"
        ]),
        (5, "Cloud Basics", "What the cloud is, and how its main services fit together.", null,
        [
            "What the cloud is", "Regions and zones", "Compute", "Storage", "Networking", "Costs"
        ]),
        (6, "Clean Architecture", "Structure a .NET solution so that its business rules stay independent of frameworks.", LauraThompsonId,
            CleanArchitectureLessons())
    ];

    public static readonly string[] SampleStudentNames =
    [
        "Olivia Smith", "Liam Williams", "Emma Brown", "Noah Jones", "Ava Garcia",
        "Mason Miller", "Sophia Davis", "Lucas Rodriguez", "Isabella Martinez", "Logan Hernandez",
        "Mia Lopez", "James Gonzalez", "Charlotte Wilson", "Benjamin Anderson", "Amelia Thomas",
        "Elijah Taylor", "Harper Moore", "Alexander Jackson", "Evelyn Martin", "Daniel Lee",
        "Abigail Perez", "Henry Thompson", "Emily White", "Jackson Harris", "Ella Sanchez",
        "Sebastian Clark", "Scarlett Ramirez", "Aiden Lewis", "Grace Robinson", "Matthew Walker",
        "Chloe Young", "Samuel Allen", "Victoria King", "David Wright", "Riley Scott",
        "Joseph Torres", "Aria Nguyen", "Carter Hill", "Lily Flores", "Owen Green",
        "Zoey Adams", "Wyatt Nelson", "Hannah Baker", "John Hall", "Nora Rivera",
        "Jack Campbell", "Layla Mitchell", "Luke Carter", "Zoe Roberts", "Gabriel Turner"
    ];

    public static object[] Instructors() =>
    [
        new { Id = LauraThompsonId, Name = "Dr. Laura Thompson" }
    ];

    // Courses 3, 4 and 6 have a price for the day the school turns payments on; in the first term, every course is free.
    private static readonly Dictionary<int, int> PricesInCents = new()
    {
        [3] = 4900,
        [4] = 3900,
        [6] = 7900
    };

    public static object[] Courses() =>
        CourseList
            .Select(course => (object)new
            {
                course.Id,
                course.Title,
                course.Summary,
                course.InstructorId,
                Status = course.InstructorId is null ? CourseStatus.Draft : CourseStatus.Published,
                Seats = 200,
                PriceCents = PricesInCents.GetValueOrDefault(course.Id),
                ReviewCount = 0
            })
            .ToArray();

    public static object[] Lessons()
    {
        var lessons = new List<object>();
        var lessonId = 1;
        foreach (var course in CourseList)
        {
            for (var index = 0; index < course.Lessons.Length; index++)
            {
                lessons.Add(new
                {
                    Id = lessonId,
                    CourseId = course.Id,
                    Number = index + 1,
                    Title = course.Lessons[index],
                    Minutes = 8 + (lessonId * 7 % 13)
                });
                lessonId++;
            }
        }

        return lessons.ToArray();
    }

    // Clean Architecture has sixty lessons: twelve modules of five lessons each.
    private static string[] CleanArchitectureLessons()
    {
        string[] modules =
        [
            "Layers and dependencies", "The domain model", "Entities and value objects", "Use cases",
            "Ports and adapters", "Persistence", "The web layer", "Validation", "Cross-cutting concerns",
            "Testing each layer", "Modular monoliths", "Evolving the architecture"
        ];
        string[] parts = ["Why it matters", "The building blocks", "A worked example", "Common mistakes", "Exercise review"];

        return modules
            .SelectMany(module => parts.Select(part => $"{module}: {part}"))
            .ToArray();
    }
}
