using System.ComponentModel;
using System.Security.Claims;
using CollectPlayAchieve.Api.Infrastructure;
using JetBrains.Annotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CollectPlayAchieve.Api.Features.Auth;

[UsedImplicitly]
internal sealed class AuthEndpoints : IEndpoint
{
    private const string Auth = "Auth";

    public void MapEndpoint(IEndpointRouteBuilder builder)
    {
        builder
            .MapGet("/auth/me", GetCurrentUser)
            .RequireAuthorization()
            .WithName(nameof(GetCurrentUser))
            .WithTags(Auth)
            .WithSummary("Get the current user")
            .WithDescription(
                "Returns the authenticated user's identity and roles. Unexpected errors return a problem containing a traceId."
            )
            .Produces<CurrentUserResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        builder
            .MapPost("/auth/login", Login)
            .WithName(nameof(Login))
            .WithTags(Auth)
            .WithSummary("Log in")
            .WithDescription(
                "Authenticates a username and password and sets a persistent authentication cookie. "
                    + "Invalid credentials or a locked account "
                    + "return the same error. Unexpected errors return a problem containing a traceId."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        builder
            .MapPost("/auth/logout", Logout)
            .WithName(nameof(Logout))
            .RequireAuthorization()
            .WithTags(Auth)
            .WithSummary("Log out")
            .WithDescription(
                "Clears the current authentication cookie. Unexpected errors return a problem containing a traceId."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> GetCurrentUser(
        ClaimsPrincipal user,
        IQueryHandler<CurrentUserQuery, CurrentUserResponse> handler,
        CancellationToken cancellationToken
    )
    {
        var result = await handler.Handle(
            new CurrentUserQuery(user.FindFirstValue(ClaimTypes.NameIdentifier)),
            cancellationToken
        );
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> Login(
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] LoginRequest request,
        ICommandHandler<LoginCommand> handler,
        CancellationToken cancellationToken
    )
    {
        // The body can be empty, despite the non-nullable OpenAPI contract.
        // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
        var command = new LoginCommand(request?.Username, request?.Password);
        var result = await handler.Handle(command, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> Logout(
        ICommandHandler<LogoutCommand> handler,
        CancellationToken cancellationToken
    )
    {
        var result = await handler.Handle(LogoutCommand.Instance, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    [UsedImplicitly]
    [Description("Username and password for cookie authentication.")]
    private sealed record LoginRequest(
        [property: Description("The user's username.")] string Username,
        [property: Description("The user's password.")] string Password
    );
}
