using Microsoft.AspNetCore.Mvc.Testing;
using TUnit.AspNetCore;

namespace CollectPlayAchieve.Api.Tests;

internal static class WebApplicationFactoryExtensions
{
    extension(TestWebApplicationFactory<Program> factory)
    {
        public HttpClient CreateClient(string baseAddress) =>
            WithBaseAddress(factory.CreateClient(), baseAddress);
    }

    extension(WebApplicationFactory<Program> factory)
    {
        public HttpClient CreateClient(string baseAddress) =>
            WithBaseAddress(factory.CreateClient(), baseAddress);
    }

    private static HttpClient WithBaseAddress(HttpClient client, string baseAddress)
    {
        client.BaseAddress = new Uri(baseAddress);
        return client;
    }
}
