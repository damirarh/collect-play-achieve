using System.Reflection;
using CollectPlayAchieve.Api.Data;
using Microsoft.AspNetCore.DataProtection;

namespace CollectPlayAchieve.Api.Infrastructure;

internal static class OpenApiBuildTimeExtensions
{
    private const string OpenApiDocumentGeneratorAssemblyName = "GetDocument.Insider";

    private static bool IsOpenApiDocumentGeneration =>
        Assembly.GetEntryAssembly()?.GetName().Name == OpenApiDocumentGeneratorAssemblyName;

    extension(IServiceCollection services)
    {
        public IServiceCollection AddAppDataProtection()
        {
            var dataProtection = services.AddDataProtection();
            if (IsOpenApiDocumentGeneration)
            {
                dataProtection.UseEphemeralDataProtectionProvider();
            }
            else
            {
                dataProtection.PersistKeysToDbContext<AppDbContext>();
            }

            return services;
        }
    }

    extension(WebApplication app)
    {
        public async Task MigrateDatabaseOnStartupAsync()
        {
            if (!IsOpenApiDocumentGeneration)
            {
                await app.MigrateDatabaseAsync();
            }
        }
    }
}
