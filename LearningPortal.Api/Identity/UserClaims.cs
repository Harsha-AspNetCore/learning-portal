using System.Security.Claims;

// Reads the claims that the portal needs, under their short names (oid, name, email)
// or under the long names that ASP.NET Core maps them to by default.
public static class UserClaims
{
    private const string ObjectIdLongName = "http://schemas.microsoft.com/identity/claims/objectidentifier";

    public static string? ObjectId(ClaimsPrincipal user) =>
        user.FindFirstValue("oid") ?? user.FindFirstValue(ObjectIdLongName);

    public static string? Name(ClaimsPrincipal user) =>
        user.FindFirstValue("name") ?? user.FindFirstValue(ClaimTypes.Name);

    public static string? Email(ClaimsPrincipal user) =>
        user.FindFirstValue("email") ?? user.FindFirstValue(ClaimTypes.Email);
}
