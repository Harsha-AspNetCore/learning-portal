using System.Reflection;

// The app's version: 1.0.0 on our machines, and the pipeline's VERSION in a release (dotnet build or publish with -p:Version).
public static class AppVersion
{
    public static string Current { get; } = FromInformationalVersion(
        typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion);

    // The SDK adds the commit after a plus sign, such as 1.0.3+4f2a9c1, so only the part before it is the version.
    public static string FromInformationalVersion(string? informationalVersion)
    {
        if (string.IsNullOrEmpty(informationalVersion))
        {
            return "1.0.0";
        }

        var plus = informationalVersion.IndexOf('+');
        return plus < 0 ? informationalVersion : informationalVersion[..plus];
    }
}
