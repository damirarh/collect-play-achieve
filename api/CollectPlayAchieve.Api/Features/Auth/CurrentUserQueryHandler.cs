using System.ComponentModel;
using CollectPlayAchieve.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;

namespace CollectPlayAchieve.Api.Features.Auth;

internal sealed record CurrentUserQuery(string? UserId) : IQuery<CurrentUserResponse>;

[Description("Information about the current authenticated user.")]
internal sealed record CurrentUserResponse(
    [property: Description("The user's username.")] string Username,
    [property: Description("Whether the user is an administrator.")] bool IsAdmin
);

internal sealed class CurrentUserQueryHandler(UserManager<IdentityUser> userManager)
    : IQueryHandler<CurrentUserQuery, CurrentUserResponse>
{
    public async Task<Result<CurrentUserResponse>> Handle(
        CurrentUserQuery query,
        CancellationToken cancellationToken
    )
    {
        var user = query.UserId is null ? null : await userManager.FindByIdAsync(query.UserId);
        if (user is null)
        {
            return Result<CurrentUserResponse>.Failure(Error.Authentication.Required);
        }

        var username = user.UserName
            ?? throw new InvalidOperationException("The user has no username.");
        var isAdmin = await userManager.IsInRoleAsync(user, AuthRoles.Administrator);
        return Result<CurrentUserResponse>.Success(new CurrentUserResponse(username, isAdmin));
    }
}
