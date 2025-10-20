using BuildingBlocks.Auth;
using Microsoft.EntityFrameworkCore;
using Stores.Domain;
using Stores.Infrastructure;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKeycloakJwt(builder.Configuration)
    .AddSwaggerWithJwt();

builder.Services.AddDbContext<StoresDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("Stores")
        ?? Environment.GetEnvironmentVariable("POSTGRES_STORES")
        ?? "Host=postgres;Database=stores;Username=postgres;Password=postgres";
    options.UseNpgsql(cs);
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StoresDbContext>();
    var pending = await db.Database.GetPendingMigrationsAsync();
    if (pending.Any()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/store-categories", async (StoresDbContext db, CancellationToken ct) =>
    Results.Ok(await db.StoreCategories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)))
    .RequireAuthorization();

app.MapPost("/api/store-categories", async (StoresDbContext db, StoreCategory c, CancellationToken ct) =>
{
    db.Add(c);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/store-categories/{c.Id}", c);
}).RequireAuthorization();

app.MapPut("/api/store-categories/{id:guid}", async (StoresDbContext db, Guid id, StoreCategory dto, CancellationToken ct) =>
{
    var entity = await db.StoreCategories.FindAsync(new object?[] { id }, ct);
    if (entity is null) return Results.NotFound();
    entity.Name = dto.Name;
    entity.Touch();
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapDelete("/api/store-categories/{id:guid}", async (StoresDbContext db, Guid id, CancellationToken ct) =>
{
    var entity = await db.StoreCategories.FindAsync(new object?[] { id }, ct);
    if (entity is null) return Results.NotFound();
    db.Remove(entity);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapGet("/api/stores", async (StoresDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Stores.Include(x => x.Category).AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)))
    .RequireAuthorization();

app.MapPost("/api/stores", async (StoresDbContext db, Store s, CancellationToken ct) =>
{
    db.Add(s);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/stores/{s.Id}", s);
}).RequireAuthorization();

app.MapPut("/api/stores/{id:guid}", async (StoresDbContext db, Guid id, Store dto, CancellationToken ct) =>
{
    var entity = await db.Stores.FindAsync(new object?[] { id }, ct);
    if (entity is null) return Results.NotFound();
    entity.Name = dto.Name;
    entity.CategoryId = dto.CategoryId;
    entity.Touch();
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapDelete("/api/stores/{id:guid}", async (StoresDbContext db, Guid id, CancellationToken ct) =>
{
    var entity = await db.Stores.FindAsync(new object?[] { id }, ct);
    if (entity is null) return Results.NotFound();
    db.Remove(entity);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapGet("/api/branches", async (StoresDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Branches.AsNoTracking().ToListAsync(ct)))
    .RequireAuthorization();

app.MapPost("/api/branches", async (StoresDbContext db, Branch b, CancellationToken ct) =>
{
    db.Add(b);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/branches/{b.Id}", b);
}).RequireAuthorization();

app.MapGet("/api/cashiers", async (StoresDbContext db, CancellationToken ct) =>
    Results.Ok(await db.Cashiers.AsNoTracking().ToListAsync(ct)))
    .RequireAuthorization();

app.MapPost("/api/cashiers", async (StoresDbContext db, Cashier c, CancellationToken ct) =>
{
    db.Add(c);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/cashiers/{c.Id}", c);
}).RequireAuthorization();

// Batch lookup for stores with category
app.MapGet("/api/stores/lookup", async ([FromQuery] Guid[] ids, StoresDbContext db, CancellationToken ct) =>
{
    if (ids.Length == 0) return Results.Ok(Array.Empty<object>());
    var data = await db.Stores.Include(s => s.Category)
        .Where(s => ids.Contains(s.Id))
        .Select(s => new { s.Id, s.Name, s.CategoryId, CategoryName = s.Category != null ? s.Category.Name : null as string })
        .ToListAsync(ct);
    return Results.Ok(data);
}).RequireAuthorization();

app.Run();
