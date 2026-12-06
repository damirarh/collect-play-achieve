using CollectPlayAchieve.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;

namespace CollectPlayAchieve.Api.Features.Auth;

internal sealed record LoginCommand(string? Username, string? Password) : ICommand;

internal sealed class LoginCommandHandler(SignInManager<IdentityUser> signInManager)
    : ICommandHandler<LoginCommand>
{
    public async Task<Result> Handle(LoginCommand command, CancellationToken cancellationToken)
    {
        var result = await signInManager.PasswordSignInAsync(
            command.Username!,
            command.Password!,
            isPersistent: true,
            lockoutOnFailure: true
        );
        return result.Succeeded
            ? Result.Success()
            : Result.Failure(Error.Authentication.InvalidCredentials);
    }
}
