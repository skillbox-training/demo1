using BuildingBlocks.Auth;
using Catalog.Domain;
using Catalog.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Catalog.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKeycloakJwt(builder.Configuration)
    .AddSwaggerWithJwt();

builder.Services.AddDbContext<CatalogDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("Catalog")
        ?? Environment.GetEnvironmentVariable("POSTGRES_CATALOG")
        ?? "Host=postgres;Database=catalog;Username=postgres;Password=postgres";
    options.UseNpgsql(cs);
});

var app = builder.Build();

// Apply migrations at startup
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    var pending = await db.Database.GetPendingMigrationsAsync();
    if (pending.Any()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/categories", async (CatalogDbContext db, CancellationToken ct) =>
{
    var list = await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
    return Results.Ok(list);
}).RequireAuthorization();

app.MapPost("/api/categories", async (CatalogDbContext db, Category c, CancellationToken ct) =>
{
    db.Add(c);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/categories/{c.Id}", c);
}).RequireAuthorization();

app.MapPut("/api/categories/{id:guid}", async (CatalogDbContext db, Guid id, Category dto, CancellationToken ct) =>
{
    var cat = await db.Categories.FindAsync(new object?[] { id }, ct);
    if (cat is null) return Results.NotFound();
    cat.Name = dto.Name;
    cat.Description = dto.Description;
    cat.Touch();
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapDelete("/api/categories/{id:guid}", async (CatalogDbContext db, Guid id, CancellationToken ct) =>
{
    var cat = await db.Categories.FindAsync(new object?[] { id }, ct);
    if (cat is null) return Results.NotFound();
    db.Remove(cat);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapGet("/api/products", async (CatalogDbContext db, CancellationToken ct) =>
{
    var list = await db.Products.Include(x => x.Category).AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
    return Results.Ok(list);
}).RequireAuthorization();

// Batch product lookup for mapping by receipts
app.MapGet("/api/products/lookup", async (CatalogDbContext db, [AsParameters] ProductLookupQuery q, CancellationToken ct) =>
{
    if (q.Ids?.Length > 0)
    {
        var data = await db.Products.Include(p => p.Category)
            .Where(p => q.Ids.Contains(p.Id))
            .Select(p => new { p.Id, p.Name, p.CategoryId, CategoryName = p.Category != null ? p.Category.Name : null as string })
            .ToListAsync(ct);
        return Results.Ok(data);
    }
    if (!string.IsNullOrWhiteSpace(q.Search))
    {
        var data = await db.Products.Include(p => p.Category)
            .Where(p => p.Name.ToLower().Contains(q.Search!.ToLower()))
            .OrderBy(p => p.Name)
            .Take(50)
            .Select(p => new { p.Id, p.Name, p.CategoryId, CategoryName = p.Category != null ? p.Category.Name : null as string })
            .ToListAsync(ct);
        return Results.Ok(data);
    }
    return Results.Ok(Array.Empty<object>());
}).RequireAuthorization();

app.MapPost("/api/products", async (CatalogDbContext db, Product p, CancellationToken ct) =>
{
    db.Add(p);
    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/products/{p.Id}", p);
}).RequireAuthorization();

app.MapPut("/api/products/{id:guid}", async (CatalogDbContext db, Guid id, Product dto, CancellationToken ct) =>
{
    var entity = await db.Products.FindAsync(new object?[] { id }, ct);
    if (entity is null) return Results.NotFound();
    entity.Name = dto.Name;
    entity.CategoryId = dto.CategoryId;
    entity.Touch();
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.MapDelete("/api/products/{id:guid}", async (CatalogDbContext db, Guid id, CancellationToken ct) =>
{
    var entity = await db.Products.FindAsync(new object?[] { id }, ct);
    if (entity is null) return Results.NotFound();
    db.Remove(entity);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.Run();
