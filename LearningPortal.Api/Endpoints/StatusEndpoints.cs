// The app's name, its version and its environment, for the smoke checks and for people.
public static class StatusEndpoints
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/status", (IWebHostEnvironment environment) =>
            Results.Ok(new StatusResponse("learning-api", AppVersion.Current, environment.EnvironmentName)))
            .AllowAnonymous();
    }
}

public record StatusResponse(string Name, string Version, string Environment);
