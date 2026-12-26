using CollectPlayAchieve.Api.Features.Auth;
using CollectPlayAchieve.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace CollectPlayAchieve.Api.Tests.Features.Auth;

internal sealed class CurrentUserQueryHandlerTests : ApiTestBase
{
    [Test]
    public async Task CurrentUser_ReportsAdministratorAmongOtherRoles()
    {
        using var scope = Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var user = new IdentityUser { UserName = "player" };
        await Assert.That((await users.CreateAsync(user, "SecurePass123!")).Succeeded).IsTrue();
        await Assert
            .That((await roles.CreateAsync(new IdentityRole("Administrator"))).Succeeded)
            .IsTrue();
        await Assert.That((await roles.CreateAsync(new IdentityRole("Second"))).Succeeded).IsTrue();
        await Assert
            .That((await users.AddToRolesAsync(user, ["Administrator", "Second"])).Succeeded)
            .IsTrue();

        var handler = new CurrentUserQueryHandler(users);
        var result = await handler.Handle(new CurrentUserQuery(user.Id), CancellationToken.None);

        await Assert.That(result.IsSuccess).IsTrue();
        await Assert.That(result.Value.Username).IsEqualTo("player");
        await Assert.That(result.Value.IsAdmin).IsTrue();
    }

    [Test]
    [Arguments(null)]
    [Arguments("missing")]
    public async Task CurrentUser_MissingUser_ReturnsAuthenticationRequired(string? id)
    {
        using var scope = Factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var handler = new CurrentUserQueryHandler(users);
        var result = await handler.Handle(new CurrentUserQuery(id), CancellationToken.None);

        await Assert.That(result.Error.Code).IsEqualTo(Error.Authentication.Required.Code);
    }
}
