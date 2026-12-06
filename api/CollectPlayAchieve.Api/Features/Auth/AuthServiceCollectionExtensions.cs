using CollectPlayAchieve.Api.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CollectPlayAchieve.Api.Features.Auth;

internal static class AuthServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        public void ConfigureAuthCookie(IHostEnvironment environment)
        {
            services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                options.Cookie.Path = "/";
                options.Events.OnRedirectToLogin = context =>
                    WriteAuthenticationError(context, Error.Authentication.Required);
                options.Events.OnRedirectToAccessDenied = context =>
                    WriteAuthenticationError(context, Error.Common.Forbidden);
            });
        }
    }

    private static Task WriteAuthenticationError(
        RedirectContext<CookieAuthenticationOptions> context,
        Error error
    )
    {
        return Result.Failure(error).ToProblemDetails().ExecuteAsync(context.HttpContext);
    }
}
