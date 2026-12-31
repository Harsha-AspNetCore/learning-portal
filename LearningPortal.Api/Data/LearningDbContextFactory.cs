using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

// Used only by the EF Core tools: dotnet ef migrations add, and the migration bundle that the pipeline runs.
// The tools then don't start the API's host, so they need no credential, no Redis and no Service Bus.
// A bundle gets the real database from its --connection option.
public class LearningDbContextFactory : IDesignTimeDbContextFactory<LearningDbContext>
{
    public LearningDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LearningDbContext>()
            .UseAzureSql("Server=localhost,1433;Database=LearningPortal;Integrated Security=False;TrustServerCertificate=True")
            .Options;

        return new LearningDbContext(options);
    }
}
