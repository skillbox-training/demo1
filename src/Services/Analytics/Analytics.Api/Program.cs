using Analytics.Domain;
using Analytics.Infrastructure;
using BuildingBlocks.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKeycloakJwt(builder.Configuration)
    .AddSwaggerWithJwt();

builder.Services.AddStackExchangeRedisCache(o =>
{
    o.Configuration = builder.Configuration.GetConnectionString("Redis")
        ?? Environment.GetEnvironmentVariable("REDIS_CONNECTION")
        ?? "redis:6379";
});

builder.Services.AddDbContext<AnalyticsDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("Analytics")
        ?? Environment.GetEnvironmentVariable("POSTGRES_ANALYTICS")
        ?? "Host=postgres;Database=analytics;Username=postgres;Password=postgres";
    options.UseNpgsql(cs);
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AnalyticsDbContext>();
    var pending = await db.Database.GetPendingMigrationsAsync();
    if (pending.Any()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

// These endpoints would normally query a materialized aggregated store. Placeholder implementations return empty arrays.

app.MapGet("/api/analytics/daily", async (IDistributedCache cache, CancellationToken ct) =>
{
    var key = $"daily:{DateOnly.FromDateTime(DateTime.UtcNow)}";
    var cached = await cache.GetStringAsync(key, ct);
    if (cached is not null) return Results.Text(cached, "application/json");
    var data = Array.Empty<DailySpendDto>();
    await cache.SetStringAsync(key, System.Text.Json.JsonSerializer.Serialize(data), ct);
    return Results.Ok(data);
}).RequireAuthorization();

app.MapGet("/api/analytics/monthly-avg", async (IDistributedCache cache, CancellationToken ct) =>
{
    var key = "monthly-avg";
    var cached = await cache.GetStringAsync(key, ct);
    if (cached is not null) return Results.Text(cached, "application/json");
    var data = Array.Empty<MonthlyAverageDto>();
    await cache.SetStringAsync(key, System.Text.Json.JsonSerializer.Serialize(data), ct);
    return Results.Ok(data);
}).RequireAuthorization();

app.MapGet("/api/analytics/category-share", async (IDistributedCache cache, CancellationToken ct) =>
{
    var key = "category-share:current-month";
    var cached = await cache.GetStringAsync(key, ct);
    if (cached is not null) return Results.Text(cached, "application/json");
    var data = Array.Empty<CategoryShareDto>();
    await cache.SetStringAsync(key, System.Text.Json.JsonSerializer.Serialize(data), ct);
    return Results.Ok(data);
}).RequireAuthorization();

app.Run();
