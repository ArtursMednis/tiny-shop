using System.Collections.Concurrent;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// In memory on purpose: session 1 shows what happens to this data when the
// container is replaced. PostgreSQL takes over in session 2.
var orders = new ConcurrentDictionary<Guid, Order>();

app.MapGet("/", () => new
{
    service = "orders-api",
    host = Environment.MachineName,
    environment = app.Environment.EnvironmentName
});

app.MapGet("/orders", () => orders.Values.OrderBy(o => o.CreatedAt));

app.MapGet("/orders/{id:guid}", (Guid id) =>
    orders.TryGetValue(id, out var order) ? Results.Ok(order) : Results.NotFound());

app.MapPost("/orders", (CreateOrder request) =>
{
    if (string.IsNullOrWhiteSpace(request.Product) || request.Quantity < 1)
        return Results.BadRequest(new { error = "product is required and quantity must be at least 1" });

    var order = new Order(Guid.NewGuid(), request.Product, request.Quantity, "pending", DateTimeOffset.UtcNow);
    orders[order.Id] = order;
    app.Logger.LogInformation("Order {OrderId} created", order.Id);
    return Results.Created($"/orders/{order.Id}", order);
});

app.Run();

record CreateOrder(string? Product, int Quantity);
record Order(Guid Id, string Product, int Quantity, string Status, DateTimeOffset CreatedAt);
