using CollectPlayAchieve.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;

namespace CollectPlayAchieve.Api.Features.Auth;

internal sealed record LogoutCommand : ICommand
{
    private LogoutCommand() { }

    public static LogoutCommand Instance { get; } = new();
}

internal sealed class LogoutCommandHandler(SignInManager<IdentityUser> signInManager)
    : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        await signInManager.SignOutAsync();
        return Result.Success();
    }
}
