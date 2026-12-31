using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;
using Xunit;

namespace OrdersApi.Tests;

// Starts a real PostgreSQL in Docker for these tests and removes it afterwards.
public sealed class OrdersApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:18").Build();
    private WebApplicationFactory<Program>? _factory;

    public HttpClient Client { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _db.StartAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:Orders", _db.GetConnectionString()));
        Client = _factory.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null) await _factory.DisposeAsync();
        await _db.DisposeAsync();
    }
}

public sealed class OrdersApiTests(OrdersApiFixture fixture) : IClassFixture<OrdersApiFixture>
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_placed_order_can_be_read_back()
    {
        var created = await fixture.Client.PostAsJsonAsync("/orders", new { product = "Keyboard", quantity = 2 }, Cancel);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var order = await created.Content.ReadFromJsonAsync<OrderResponse>(Cancel);

        var stored = await fixture.Client.GetFromJsonAsync<OrderResponse>($"/orders/{order!.Id}", Cancel);

        Assert.Equal("Keyboard", stored!.Product);
        Assert.Equal(2, stored.Quantity);
        Assert.Equal("pending", stored.Status);
    }

    [Theory]
    [InlineData("Keyboard", 0)]
	[InlineData("Keyboard", 101)]
    [InlineData("", 1)]
    public async Task An_invalid_order_is_rejected(string product, int quantity)
    {
        var response = await fixture.Client.PostAsJsonAsync("/orders", new { product, quantity }, Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_order_is_not_found()
    {
        var response = await fixture.Client.GetAsync($"/orders/{Guid.NewGuid()}", Cancel);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed record OrderResponse(Guid Id, string Product, int Quantity, string Status);
}
