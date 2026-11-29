using Aspire.Hosting.Yarp.Transforms;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var api = builder
    .AddDotnetProject("api", "../CollectPlayAchieve.Api/CollectPlayAchieve.Api.csproj")
    .WithExternalHttpEndpoints();

var web = builder
    .AddViteApp("web", "../../web")
    .WithPnpm()
    .PublishAsPackageScript()
    .WithExternalHttpEndpoints();

var gateway = builder
    .AddYarp("gateway")
    .WithConfiguration(yarp =>
    {
        yarp.AddRoute(web);
        yarp.AddRoute("/api/{**catch-all}", api).WithTransformPathRemovePrefix("/api");
    });

if (builder.Configuration.GetValue<bool>("Sandbox:Enabled"))
{
    gateway.WithHostPort(8080).WithEndpoint("http", endpoint => endpoint.TargetHost = "0.0.0.0");
}

builder.Build().Run();
