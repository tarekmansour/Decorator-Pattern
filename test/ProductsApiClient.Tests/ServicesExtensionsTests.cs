using Microsoft.Extensions.DependencyInjection;
using ProductsApiClient.DependencyInjection;
using ProductsApiClient.Models;
using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace ProductsApiClient.Tests;

public class ServicesExtensionsTests
{
    private static readonly Uri BaseAddress = new("https://products.test/");

    [Fact(DisplayName = "AddProductsClient registers a client that calls the API every time")]
    public async Task AddProductsClient_CallsTheApiEveryTime()
    {
        var api = new StubApi();
        var services = new ServiceCollection();
        services.AddProductsClient(BaseAddress).ConfigurePrimaryHttpMessageHandler(() => api);
        using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<IProductsClient>();
        await client.GetByIdAsync(StubApi.Product.Id);
        var product = await client.GetByIdAsync(StubApi.Product.Id);

        Assert.Equal(StubApi.Product, product);
        Assert.Equal(2, api.Calls);
    }

    [Fact(DisplayName = "AddCachedProductsClient calls the API once, then uses the cache")]
    public async Task AddCachedProductsClient_CallsTheApiOnce()
    {
        var api = new StubApi();
        var services = new ServiceCollection();
        services.AddCachedProductsClient(BaseAddress).ConfigurePrimaryHttpMessageHandler(() => api);
        using var provider = services.BuildServiceProvider();

        var client = provider.GetRequiredService<IProductsClient>();
        await client.GetByIdAsync(StubApi.Product.Id);
        var product = await client.GetByIdAsync(StubApi.Product.Id);

        Assert.IsType<CachedProductsClient>(client);
        Assert.Equal(StubApi.Product, product);
        Assert.Equal(1, api.Calls);
    }

    private sealed class StubApi : HttpMessageHandler
    {
        public static readonly Product Product = new(Guid.NewGuid(), "ProductName", "ProductSupplier", 5.10m);

        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Product) });
        }
    }
}
