using System.Runtime.CompilerServices;
using CollectPlayAchieve.Api.Data;
using CollectPlayAchieve.Api.Features.Auth;
using CollectPlayAchieve.Api.Infrastructure;
using CollectPlayAchieve.Api.Options;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;

[assembly: InternalsVisibleTo("CollectPlayAchieve.Api.Tests")]

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_1;
    options.AddSchemaTransformer<ProblemDetailsSchemaTransformer>();
    options.AddDocumentTransformer<ApiMetadataDocumentTransformer>();
});
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<UnhandledExceptionHandler>();

builder.Services.AddOptions<AppOptions>().BindConfiguration(AppOptions.SectionName);
builder.Services.AddAppDbContext();
builder.Services.AddAppDataProtection();
builder
    .Services.AddIdentityCore<IdentityUser>()
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.ConfigureAuthCookie(builder.Environment);
builder.Services.AddAuthorization();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor
        | ForwardedHeaders.XForwardedProto
        | ForwardedHeaders.XForwardedHost
);
builder.Services.Scan(scan =>
    scan.FromAssemblyOf<Program>().AddHandlerClasses().AddValidatorClasses().AddEndpointClasses()
);

builder.Services.AddValidationDecorators();
builder.Services.AddLoggingDecorators();

var app = builder.Build();

await app.MigrateDatabaseOnStartupAsync();

// Configure the HTTP request pipeline.
app.UseExceptionHandler();
app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapEndpoints();

await app.RunAsync();
