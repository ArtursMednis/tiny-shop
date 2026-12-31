using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Orders")
    ?? throw new InvalidOperationException("Set ConnectionStrings__Orders to the PostgreSQL connection string.");
builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));

var app = builder.Build();
var db = app.Services.GetRequiredService<NpgsqlDataSource>();

// Good enough for now. Proper migrations come in session 18.
await using (var create = db.CreateCommand("""
    CREATE TABLE IF NOT EXISTS orders (
        id         uuid PRIMARY KEY,
        product    text NOT NULL,
        quantity   int NOT NULL,
        status     text NOT NULL,
        created_at timestamptz NOT NULL
    )
    """))
{
    await create.ExecuteNonQueryAsync();
}

app.MapGet("/", () => new
{
    service = "orders-api",
    host = Environment.MachineName,
    environment = app.Environment.EnvironmentName
});

app.MapGet("/orders", async () =>
{
    await using var cmd = db.CreateCommand(
        "SELECT id, product, quantity, status, created_at FROM orders ORDER BY created_at DESC LIMIT 50");
    await using var reader = await cmd.ExecuteReaderAsync();
    var orders = new List<Order>();
    while (await reader.ReadAsync()) orders.Add(ReadOrder(reader));
    return orders;
});

app.MapGet("/orders/{id:guid}", async (Guid id) =>
{
    await using var cmd = db.CreateCommand(
        "SELECT id, product, quantity, status, created_at FROM orders WHERE id = $1");
    cmd.Parameters.AddWithValue(id);
    await using var reader = await cmd.ExecuteReaderAsync();
    return await reader.ReadAsync() ? Results.Ok(ReadOrder(reader)) : Results.NotFound();
});

app.MapPost("/orders", async (CreateOrder request) =>
{
    if (string.IsNullOrWhiteSpace(request.Product) || request.Quantity is < 1 or > 100)
        return Results.BadRequest(new { error = "product is required and quantity must be at least 1" });

    var order = new Order(Guid.NewGuid(), request.Product, request.Quantity, "pending", DateTime.UtcNow);
    await using var cmd = db.CreateCommand(
        "INSERT INTO orders (id, product, quantity, status, created_at) VALUES ($1, $2, $3, $4, $5)");
    cmd.Parameters.AddWithValue(order.Id);
    cmd.Parameters.AddWithValue(order.Product);
    cmd.Parameters.AddWithValue(order.Quantity);
    cmd.Parameters.AddWithValue(order.Status);
    cmd.Parameters.AddWithValue(order.CreatedAt);
    await cmd.ExecuteNonQueryAsync();

    app.Logger.LogInformation("Order {OrderId} created", order.Id);
    return Results.Created($"/orders/{order.Id}", order);
});

app.Run();

static Order ReadOrder(NpgsqlDataReader r) =>
    new(r.GetGuid(0), r.GetString(1), r.GetInt32(2), r.GetString(3), r.GetDateTime(4));

record CreateOrder(string? Product, int Quantity);
record Order(Guid Id, string Product, int Quantity, string Status, DateTime CreatedAt);
