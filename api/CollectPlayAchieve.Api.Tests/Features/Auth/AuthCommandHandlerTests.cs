using CollectPlayAchieve.Api.Features.Auth;
using CollectPlayAchieve.Api.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace CollectPlayAchieve.Api.Tests.Features.Auth;

internal sealed class AuthCommandHandlerTests : ApiTestBase
{
    private const string Password = "SecurePass123!";
    private const string UserName = "admin";

    [Test]
    public async Task LoginAndLogout_HandlersIssueAndClearCookie()
    {
        using var scope = Factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var creation = await userManager.CreateAsync(
            new IdentityUser { UserName = UserName },
            Password
        );
        await Assert.That(creation.Succeeded).IsTrue();

        var context = new DefaultHttpContext
        {
            RequestServices = services,
            Request = { Scheme = "https" },
        };
        services.GetRequiredService<IHttpContextAccessor>().HttpContext = context;
        var signInManager = services.GetRequiredService<SignInManager<IdentityUser>>();

        var login = new LoginCommandHandler(signInManager);
        var failure = await login.Handle(
            new LoginCommand(UserName, "incorrect"),
            CancellationToken.None
        );
        await Assert
            .That(failure.Error.Code)
            .IsEqualTo(Error.Authentication.InvalidCredentials.Code);
        var success = await login.Handle(
            new LoginCommand(UserName, Password),
            CancellationToken.None
        );
        await Assert.That(success.IsSuccess).IsTrue();
        var loginCookie = context
            .Response.Headers.SetCookie.Select(header => SetCookieHeaderValue.Parse(header))
            .Single(cookie =>
                cookie.Name.Equals(".AspNetCore.Identity.Application", StringComparison.Ordinal)
            );
        await Assert.That(loginCookie.Value.Length).IsGreaterThan(0);

        context.Response.Headers.Clear();
        var logout = new LogoutCommandHandler(signInManager);
        var beforeLogout = DateTimeOffset.UtcNow;
        var result = await logout.Handle(LogoutCommand.Instance, CancellationToken.None);
        await Assert.That(result.IsSuccess).IsTrue();
        var logoutCookie = context
            .Response.Headers.SetCookie.Select(header => SetCookieHeaderValue.Parse(header))
            .Single(cookie => cookie.Name.Equals(loginCookie.Name));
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
    }
}
