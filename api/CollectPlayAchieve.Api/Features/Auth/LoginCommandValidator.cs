using FluentValidation;

namespace CollectPlayAchieve.Api.Features.Auth;

internal sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Username).NotEmpty().WithMessage("Username is required.");
        RuleFor(command => command.Password).NotEmpty().WithMessage("Password is required.");
    }
}
