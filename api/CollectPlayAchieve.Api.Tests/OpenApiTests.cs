using System.Net;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CollectPlayAchieve.Api.Tests;

internal sealed class OpenApiTests : ApiTestBase
{
    [Test]
    public async Task BuildDocument_MatchesDevelopmentDocument()
    {
        var path = typeof(OpenApiTests)
            .Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "OpenApiDocumentPath")
            .Value!;
        await Assert.That(File.Exists(path)).IsTrue();

        using var buildDocument = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        await using var factory = Factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Development")
        );
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        using var developmentDocument = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync()
        );

        var buildVersion = buildDocument.RootElement.GetProperty("openapi").GetString();
        var developmentVersion = developmentDocument.RootElement.GetProperty("openapi").GetString();
        await Assert.That(buildVersion).StartsWith("3.1.");
        await Assert.That(developmentVersion).StartsWith("3.1.");
        await Assert.That(buildVersion).IsEqualTo(developmentVersion);
        await Assert
            .That(buildDocument.RootElement.GetProperty("paths"))
            .IsEquivalentJsonTo(developmentDocument.RootElement.GetProperty("paths").GetRawText());
        await Assert
            .That(buildDocument.RootElement.GetProperty("components"))
            .IsEquivalentJsonTo(
                developmentDocument.RootElement.GetProperty("components").GetRawText()
            );
        await Assert
            .That(buildDocument.RootElement.GetProperty("info"))
            .IsEquivalentJsonTo(developmentDocument.RootElement.GetProperty("info").GetRawText());
        await Assert
            .That(buildDocument.RootElement.GetProperty("servers"))
            .IsEquivalentJsonTo(
                developmentDocument.RootElement.GetProperty("servers").GetRawText()
            );
    }

    [Test]
    public async Task DevelopmentDocument_IncludesSpectralRequiredMetadata()
    {
        await using var factory = Factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Development")
        );
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var root = document.RootElement;
        var info = root.GetProperty("info");
        await Assert
            .That(root.GetProperty("servers")[0].GetProperty("url").GetString())
            .IsEqualTo("/api");
        await Assert
            .That(info.GetProperty("description").GetString())
            .IsEqualTo(
                "API endpoints for Collect Play Achieve - a game collection and achievement tracker"
            );
        await Assert
            .That(info.GetProperty("contact").GetProperty("url").GetString())
            .IsEqualTo("https://github.com/damirarh/collect-play-achieve/issues");
    }

    [Test]
    public async Task DevelopmentDocument_DescribesEveryApplicationOperation()
    {
        await using var factory = Factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Development")
        );
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var routes = factory
            .Services.GetRequiredService<EndpointDataSource>()
            .Endpoints.OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText != "/openapi/{documentName}.json")
            .ToArray();
        var unconstrainedRoutes = routes
            .Where(endpoint =>
                endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods.Count is null or 0
            )
            .Select(endpoint => endpoint.RoutePattern.RawText);
        await Assert.That(unconstrainedRoutes).IsEmpty(); // All routes should have HTTP method constraints.
        var endpoints = routes.SelectMany(endpoint =>
            (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []).Select(
                method => (Path: endpoint.RoutePattern.ToOpenApiPath(), Method: method)
            )
        );
        var descriptions = factory
            .Services.GetRequiredService<IApiDescriptionGroupCollectionProvider>()
            .ApiDescriptionGroups.Items.SelectMany(group => group.Items)
            .Where(description =>
                description.HttpMethod is not null && description.RelativePath is not null
            )
            .ToArray();
        var queryParameters = descriptions.SelectMany(description =>
            description
                .ParameterDescriptions.Where(parameter => parameter.Source == BindingSource.Query)
                .Select(parameter =>
                    (
                        Path: "/" + description.RelativePath,
                        Method: description.HttpMethod!,
                        parameter.Name
                    )
                )
        );
        var requestBodies = descriptions
            .Where(description =>
                description.ParameterDescriptions.Any(parameter =>
                    parameter.Source == BindingSource.Body || parameter.Source == BindingSource.Form
                )
            )
            .Select(description =>
                (Path: "/" + description.RelativePath, Method: description.HttpMethod!)
            );
        var errors = OpenApiDocumentationValidator.Validate(
            document.RootElement,
            endpoints,
            queryParameters,
            requestBodies
        );
        await Assert.That(errors).IsEmpty();

        var operationIds = EnumerateOperations(document.RootElement.GetProperty("paths"))
            .Select(operation => operation.GetProperty("operationId").GetString())
            .ToArray();
        await Assert.That(operationIds).IsNotEmpty();
        await Assert.That(operationIds).All(operationId => !string.IsNullOrWhiteSpace(operationId));
        await Assert.That(operationIds).HasDistinctItems(StringComparer.Ordinal);
    }

    private static IEnumerable<JsonElement> EnumerateOperations(JsonElement paths)
    {
        foreach (var path in paths.EnumerateObject())
        {
            foreach (var pathItem in path.Value.EnumerateObject())
            {
                if (pathItem.Name == "additionalOperations")
                {
                    foreach (var operation in pathItem.Value.EnumerateObject())
                    {
                        yield return operation.Value;
                    }
                }
                else if (
                    pathItem.Name
                    is "get"
                        or "put"
                        or "post"
                        or "delete"
                        or "options"
                        or "head"
                        or "patch"
                        or "trace"
                        or "query"
                )
                {
                    yield return pathItem.Value;
                }
            }
        }
    }

    [Test]
    public async Task Production_DoesNotExposeOpenApi()
    {
        await using var factory = Factory.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production")
        );
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
    }
}
