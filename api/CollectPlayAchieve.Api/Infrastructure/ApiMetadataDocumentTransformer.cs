using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace CollectPlayAchieve.Api.Infrastructure;

internal sealed class ApiMetadataDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        document.Servers = [new OpenApiServer { Url = "/api" }];
        document.Info.Description =
            "API endpoints for Collect Play Achieve - a game collection and achievement tracker";
        document.Info.Contact = new OpenApiContact
        {
            Url = new Uri("https://github.com/damirarh/collect-play-achieve/issues"),
        };
        return Task.CompletedTask;
    }
}
