using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

// Stands in for sign-in until the sign-in lecture, on our machines only: the React user picker sends
// X-Test-User with ethan, laura or ben, and this handler turns it into a user with the claims that a real token would have.
public sealed class TestUserHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestUser";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var testUser = Request.Headers["X-Test-User"].ToString().ToLowerInvariant();

        Claim[]? claims = testUser switch
        {
            "ethan" =>
            [
                new Claim("oid", DevelopmentData.EthanObjectId),
                new Claim("name", "Ethan Johnson"),
                new Claim("email", "ethan.johnson@example.com"),
                new Claim("scp", "Enrollments.ReadWrite")
            ],
            "laura" =>
            [
                new Claim("oid", "00000000-0000-0000-0000-000000000002"),
                new Claim("name", "Laura Thompson"),
                new Claim("scp", "Courses.Manage"),
                new Claim(ClaimTypes.Role, "Instructor")
            ],
            "ben" =>
            [
                new Claim("oid", "00000000-0000-0000-0000-000000000003"),
                new Claim("name", "Ben Carter"),
                new Claim("scp", "Courses.Manage"),
                new Claim(ClaimTypes.Role, "Admin")
            ],
            _ => null
        };

        if (claims is null)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var identity = new ClaimsIdentity(claims, SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
