using System.Net;
using CollectPlayAchieve.Api.Data;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace CollectPlayAchieve.Api.Tests.Features.Auth;

internal sealed class AuthEndpointsTests : ApiTestBase
{
    private const string Password = "SecurePass123!";
    private const string UserName = "admin";
    private const string SecureBaseAddress = "https://localhost";
    private const string CookieName = ".AspNetCore.Identity.Application";

    [Test]
    public async Task LoginAndLogout_UsesPersistentCookie_AndRequiresAuthentication()
    {
        using var client = Factory.CreateClient(SecureBaseAddress);
        await Register(client);

        using var login = await client.PostAsJsonAsync(
            "/auth/login",
            new { username = UserName, password = Password }
        );
        await Assert.That(login.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
        var loginCookie = login
            .Headers.GetValues("Set-Cookie")
            .Select(value => SetCookieHeaderValue.Parse(value))
            .Single(cookie => cookie.Name.Equals(CookieName, StringComparison.Ordinal));
        await Assert.That(loginCookie.Value.Length).IsGreaterThan(0);
        await Assert.That(loginCookie.Expires!.Value).IsGreaterThan(DateTimeOffset.UtcNow);
        await Assert.That(loginCookie.HttpOnly).IsTrue();
        await Assert.That(loginCookie.Secure).IsTrue();
        await Assert.That(loginCookie.SameSite).IsEqualTo(SameSiteMode.Lax);
        await Assert.That(loginCookie.Path.ToString()).IsEqualTo("/");

        var beforeLogout = DateTimeOffset.UtcNow;
        using var logout = await client.PostAsync("/auth/logout", null);
        await Assert.That(logout.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
        var logoutCookie = logout
            .Headers.GetValues("Set-Cookie")
            .Select(value => SetCookieHeaderValue.Parse(value))
            .Single(cookie => cookie.Name.Equals(CookieName, StringComparison.Ordinal));
        await Assert.That(logoutCookie.Path).IsEqualTo(loginCookie.Path);
        await Assert.That(logoutCookie.Domain).IsEqualTo(loginCookie.Domain);
        await Assert.That(logoutCookie.Value.Length).IsEqualTo(0);
        await Assert.That(logoutCookie.Expires!.Value).IsLessThan(beforeLogout);
        await Assert
            .That(logoutCookie.MaxAge)
            .IsNull()
            .Or.Member(
                maxAge => maxAge!.Value,
                maxAge => maxAge.IsLessThanOrEqualTo(TimeSpan.Zero)
            );

        using var secondLogout = await client.PostAsync("/auth/logout", null);
        await Assert.That(secondLogout.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(secondLogout.Headers.Location).IsNull();
    }

    [Test]
    public async Task Login_InvalidCredentials_ReturnsGenericFailure_AndMissingFieldsAreValidated()
    {
        using var client = Factory.CreateClient(SecureBaseAddress);
        await Register(client);

        using var wrongPassword = await client.PostAsJsonAsync(
            "/auth/login",
            new { username = UserName, password = "wrong" }
        );
        using var unknownUser = await client.PostAsJsonAsync(
            "/auth/login",
            new { username = "unknown", password = "wrong" }
        );
        await Assert
            .That(wrongPassword)
            .MatchesProblemDetails(
                (int)HttpStatusCode.Unauthorized,
                title: "Authentication.InvalidCredentials",
                detail: "Invalid username or password."
            );
        await Assert
            .That(unknownUser)
            .MatchesProblemDetails(
                (int)HttpStatusCode.Unauthorized,
                title: "Authentication.InvalidCredentials",
                detail: "Invalid username or password."
            );
        await Assert.That(wrongPassword.Headers.ToDictionary()).DoesNotContainKey("Set-Cookie");

        using var missing = await client.PostAsJsonAsync(
            "/auth/login",
            new { username = (string?)null, password = (string?)null }
        );
        IReadOnlyDictionary<string, string[]> expectedErrors = new Dictionary<string, string[]>
        {
            ["username"] = ["Username is required."],
            ["password"] = ["Password is required."],
        };
        await Assert
            .That(missing)
            .MatchesValidationProblemDetails(
                (int)HttpStatusCode.BadRequest,
                expectedErrors,
                title: "Common.ValidationFailed",
                detail: "One or more validation errors occurred."
            );
    }

    [Test]
    public async Task Login_RepeatedFailures_LockOutAccount()
    {
        using var client = Factory.CreateClient(SecureBaseAddress);
        await Register(client);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failed = await client.PostAsJsonAsync(
                "/auth/login",
                new { username = UserName, password = "wrong" }
            );
            await Assert.That(failed.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        }

        using var locked = await client.PostAsJsonAsync(
            "/auth/login",
            new { username = UserName, password = Password }
        );
        await Assert.That(locked.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(locked.Headers.ToDictionary()).DoesNotContainKey("Set-Cookie");
    }

    [Test]
    [Arguments("127.0.0.1", true)]
    [Arguments("203.0.113.1", false)]
    public async Task ForwardedScheme_OnlyTrustsKnownProxy(string remoteAddress, bool secureCookie)
    {
        await using var factory = Factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IStartupFilter>(
                    new SetRemoteAddressFilter(IPAddress.Parse(remoteAddress))
                )
            );
        });
        using var client = factory.CreateClient("http://localhost");
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");

        await Register(client);
        using var response = await client.PostAsJsonAsync(
            "/auth/login",
            new { username = UserName, password = Password }
        );
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
        var cookie = response
            .Headers.GetValues("Set-Cookie")
            .Select(value => SetCookieHeaderValue.Parse(value))
            .Single(cookie => cookie.Name.Equals(CookieName, StringComparison.Ordinal));
        await Assert.That(cookie.Secure).IsEqualTo(secureCookie);
    }

    [Test]
    public async Task PersistentCookie_SurvivesNewHostWithSameDataDirectory()
    {
        string cookieHeaderValue;
        await using (var firstFactory = Factory.WithWebHostBuilder(_ => { }))
        {
            using var firstClient = firstFactory.CreateClient(SecureBaseAddress);
            await Register(firstClient);
            using var login = await firstClient.PostAsJsonAsync(
                "/auth/login",
                new { username = UserName, password = Password }
            );
            await Assert.That(login.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
            var loginCookie = login
                .Headers.GetValues("Set-Cookie")
                .Select(value => SetCookieHeaderValue.Parse(value))
                .Single(cookie => cookie.Name.Equals(CookieName, StringComparison.Ordinal));
            cookieHeaderValue = new CookieHeaderValue(
                loginCookie.Name,
                loginCookie.Value
            ).ToString();
            using var scope = firstFactory.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await Assert.That(await dbContext.DataProtectionKeys.AnyAsync()).IsTrue();
        }

        await using var secondFactory = Factory.WithWebHostBuilder(_ => { });
        using var secondClient = secondFactory.CreateClient(SecureBaseAddress);
        secondClient.DefaultRequestHeaders.Add("Cookie", cookieHeaderValue);
        using var logout = await secondClient.PostAsync("/auth/logout", null);
        await Assert.That(logout.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
    }

    private static async Task Register(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync(
            "/init/register",
            new { username = UserName, password = Password }
        );
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NoContent);
    }

    private sealed class SetRemoteAddressFilter(IPAddress address) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) =>
            app =>
            {
                app.Use(
                    async (context, nextMiddleware) =>
                    {
                        context.Connection.RemoteIpAddress = address;
                        await nextMiddleware(context);
                    }
                );
                next(app);
            };
    }
}
