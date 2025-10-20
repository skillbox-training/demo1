using System.Text.Json;
using System.Net.Http.Json;
using BuildingBlocks.Auth;
using Microsoft.EntityFrameworkCore;
using Receipts.Domain;
using Receipts.Infrastructure;
using Receipts.Api;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddKeycloakJwt(builder.Configuration)
    .AddSwaggerWithJwt();

builder.Services.AddDbContext<ReceiptsDbContext>(options =>
{
    var cs = builder.Configuration.GetConnectionString("Receipts")
        ?? Environment.GetEnvironmentVariable("POSTGRES_RECEIPTS")
        ?? "Host=postgres;Database=receipts;Username=postgres;Password=postgres";
    options.UseNpgsql(cs);
});

// Downstream service clients
builder.Services.AddHttpClient("Stores", c =>
{
    var baseUrl = builder.Configuration["STORES_BASE_URL"] ?? Environment.GetEnvironmentVariable("STORES_BASE_URL") ?? "http://stores:8082";
    c.BaseAddress = new Uri(baseUrl);
});
builder.Services.AddHttpClient("Catalog", c =>
{
    var baseUrl = builder.Configuration["CATALOG_BASE_URL"] ?? Environment.GetEnvironmentVariable("CATALOG_BASE_URL") ?? "http://catalog:8081";
    c.BaseAddress = new Uri(baseUrl);
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReceiptsDbContext>();
    var pending = await db.Database.GetPendingMigrationsAsync();
    if (pending.Any()) await db.Database.MigrateAsync();
    else await db.Database.EnsureCreatedAsync();
}

app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();

// Daily spend totals for a date range (default last 30 days)
app.MapGet("/api/stats/daily", async (ReceiptsDbContext db, DateOnly? start, DateOnly? end, CancellationToken ct) =>
{
    var utcNow = DateTime.UtcNow;
    var startDate = start?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) ?? utcNow.AddDays(-30);
    var endDate = end?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc) ?? utcNow;

    var data = await db.Receipts.AsNoTracking()
        .Where(r => r.PurchaseDateUtc >= startDate && r.PurchaseDateUtc <= endDate)
        .GroupBy(r => DateOnly.FromDateTime(r.PurchaseDateUtc.Date))
        .Select(g => new { Day = g.Key, Total = g.Sum(x => x.Total) })
        .OrderBy(x => x.Day)
        .ToListAsync(ct);

    return Results.Ok(data);
}).RequireAuthorization();

// Monthly average daily spend for last N months (default 12)
app.MapGet("/api/stats/monthly-avg", async (ReceiptsDbContext db, int months, CancellationToken ct) =>
{
    months = months is <= 0 or > 24 ? 12 : months;
    var now = DateTime.UtcNow;
    var startMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-months + 1);

    var receipts = await db.Receipts.AsNoTracking()
        .Where(r => r.PurchaseDateUtc >= startMonth)
        .ToListAsync(ct);

    var result = receipts
        .GroupBy(r => new { r.PurchaseDateUtc.Year, r.PurchaseDateUtc.Month })
        .Select(g =>
        {
            var daysInMonth = DateTime.DaysInMonth(g.Key.Year, g.Key.Month);
            var avg = g.Sum(x => x.Total) / daysInMonth;
            return new { Year = g.Key.Year, Month = g.Key.Month, AveragePerDay = Math.Round(avg, 2) };
        })
        .OrderBy(x => x.Year).ThenBy(x => x.Month)
        .ToList();

    return Results.Ok(result);
}).RequireAuthorization();

// Category share for current month (product category or store category fallback)
app.MapGet("/api/stats/category-share/current-month", async (ReceiptsDbContext db, IHttpClientFactory http, CancellationToken ct) =>
{
    var now = DateTime.UtcNow;
    var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
    var monthEnd = monthStart.AddMonths(1).AddTicks(-1);

    var receipts = await db.Receipts.Include(r => r.Items).AsNoTracking()
        .Where(r => r.PurchaseDateUtc >= monthStart && r.PurchaseDateUtc <= monthEnd)
        .ToListAsync(ct);

    var totalMonth = receipts.Sum(r => r.Items.Sum(i => i.Price * i.Quantity));
    if (totalMonth <= 0) return Results.Ok(Array.Empty<object>());

    var storeIds = receipts.Select(r => r.StoreId).Where(id => id != Guid.Empty).Distinct().ToArray();
    var productIds = receipts.SelectMany(r => r.Items).Select(i => i.ProductId).Where(p => p.HasValue).Select(p => p!.Value).Distinct().ToArray();

    var storesClient = http.CreateClient("Stores");
    var catalogClient = http.CreateClient("Catalog");

    Dictionary<Guid, string?> storeIdToCategory = new();
    if (storeIds.Length > 0)
    {
        var resp = await storesClient.GetAsync($"/api/stores/lookup?{string.Join("&", storeIds.Select(id => $"ids={id}"))}", ct);
        if (resp.IsSuccessStatusCode)
        {
            var data = await resp.Content.ReadFromJsonAsync<List<StoreLookupDto>>(cancellationToken: ct) ?? new();
            storeIdToCategory = data.ToDictionary(x => x.Id, x => x.CategoryName);
        }
    }

    Dictionary<Guid, string?> productIdToCategory = new();
    if (productIds.Length > 0)
    {
        var resp = await catalogClient.GetAsync($"/api/products/lookup?{string.Join("&", productIds.Select(id => $"Ids={id}"))}", ct);
        if (resp.IsSuccessStatusCode)
        {
            var data = await resp.Content.ReadFromJsonAsync<List<ProductLookupDto>>(cancellationToken: ct) ?? new();
            productIdToCategory = data.ToDictionary(x => x.Id, x => x.CategoryName);
        }
    }

    var byCategory = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
    foreach (var r in receipts)
    {
        var storeCategory = storeIdToCategory.TryGetValue(r.StoreId, out var sc) ? sc : null;
        foreach (var i in r.Items)
        {
            var category = (i.ProductId.HasValue && productIdToCategory.TryGetValue(i.ProductId.Value, out var pc)) ? pc : storeCategory;
            var key = string.IsNullOrWhiteSpace(category) ? "Uncategorized" : category!;
            var amount = i.Price * i.Quantity;
            if (!byCategory.TryGetValue(key, out var sum)) sum = 0;
            byCategory[key] = sum + amount;
        }
    }

    var result = byCategory
        .Select(kv => new { Category = kv.Key, Percent = Math.Round(kv.Value / totalMonth * 100m, 2) })
        .OrderByDescending(x => x.Percent)
        .ToList();

    return Results.Ok(result);
}).RequireAuthorization();

// List receipts with store category placeholder (store category name to be joined client-side via Stores API or denormalized later)
app.MapGet("/api/receipts", async (ReceiptsDbContext db, IHttpClientFactory http, int page, int pageSize, CancellationToken ct) =>
{
    page = page <= 0 ? 1 : page; pageSize = pageSize is <= 0 or > 200 ? 50 : pageSize;
    var query = db.Receipts.AsNoTracking().OrderByDescending(x => x.PurchaseDateUtc);
    var total = await query.CountAsync(ct);
    var items = await query.Skip((page - 1) * pageSize).Take(pageSize)
        .Select(r => new { r.Id, r.PurchaseDateUtc, r.Total, r.StoreId })
        .ToListAsync(ct);

    var storeIds = items.Select(i => i.StoreId).Where(id => id != Guid.Empty).Distinct().ToArray();
    var storesClient = http.CreateClient("Stores");
    Dictionary<Guid, string?> storeIdToCategory = new();
    if (storeIds.Length > 0)
    {
        var resp = await storesClient.GetAsync($"/api/stores/lookup?{string.Join("&", storeIds.Select(id => $"ids={id}"))}", ct);
        if (resp.IsSuccessStatusCode)
        {
            var data = await resp.Content.ReadFromJsonAsync<List<StoreLookupDto>>(cancellationToken: ct) ?? new();
            storeIdToCategory = data.ToDictionary(x => x.Id, x => x.CategoryName);
        }
    }

    var enriched = items.Select(i => new
    {
        i.Id,
        i.PurchaseDateUtc,
        i.Total,
        i.StoreId,
        StoreCategory = storeIdToCategory.TryGetValue(i.StoreId, out var name) ? name : null
    });

    return Results.Ok(new { total, page, pageSize, items = enriched });
}).RequireAuthorization();

// Get receipt details with items
app.MapGet("/api/receipts/{id:guid}", async (ReceiptsDbContext db, IHttpClientFactory http, Guid id, CancellationToken ct) =>
{
    var receipt = await db.Receipts.Include(r => r.Items).AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
    if (receipt is null) return Results.NotFound();

    // fetch store category
    string? storeCategory = null;
    if (receipt.StoreId != Guid.Empty)
    {
        var storesClient = http.CreateClient("Stores");
        var resp = await storesClient.GetAsync($"/api/stores/lookup?ids={receipt.StoreId}", ct);
        if (resp.IsSuccessStatusCode)
        {
            var data = await resp.Content.ReadFromJsonAsync<List<StoreLookupDto>>(cancellationToken: ct) ?? new();
            storeCategory = data.FirstOrDefault()?.CategoryName;
        }
    }

    // fetch product categories for items
    var productIds = receipt.Items.Select(i => i.ProductId).Where(p => p.HasValue).Select(p => p!.Value).Distinct().ToArray();
    Dictionary<Guid, string?> productIdToCategory = new();
    if (productIds.Length > 0)
    {
        var catalogClient = http.CreateClient("Catalog");
        var resp = await catalogClient.GetAsync($"/api/products/lookup?{string.Join("&", productIds.Select(id => $"Ids={id}"))}", ct);
        if (resp.IsSuccessStatusCode)
        {
            var data = await resp.Content.ReadFromJsonAsync<List<ProductLookupDto>>(cancellationToken: ct) ?? new();
            productIdToCategory = data.ToDictionary(x => x.Id, x => x.CategoryName);
        }
    }

    var items = receipt.Items.Select(i => new
    {
        i.Id,
        i.Name,
        i.Quantity,
        i.Price,
        i.ProductId,
        Category = i.ProductId.HasValue && productIdToCategory.TryGetValue(i.ProductId.Value, out var cn)
            ? cn
            : storeCategory
    }).ToList();

    var result = new
    {
        receipt.Id,
        receipt.PurchaseDateUtc,
        receipt.Total,
        receipt.StoreId,
        StoreCategory = storeCategory,
        Items = items
    };

    return Results.Ok(result);
}).RequireAuthorization();

// Import receipt from FFD JSON
app.MapPost("/api/receipts:import", async (ReceiptsDbContext db, JsonElement payload, CancellationToken ct) =>
{
    // A very simplified mapper: pull essential fields if present
    DateTime purchaseDateUtc = DateTime.UtcNow;
    decimal total = 0m;
    if (payload.TryGetProperty("ticket", out var ticket))
    {
        if (ticket.TryGetProperty("document", out var document) && document.TryGetProperty("receipt", out var rec))
        {
            if (rec.TryGetProperty("dateTime", out var dt) && DateTime.TryParse(dt.GetString(), out var parsed))
                purchaseDateUtc = parsed.ToUniversalTime();
            if (rec.TryGetProperty("totalSum", out var totalSum))
                total = totalSum.GetDecimal() / 100m;
        }
    }

    var receipt = new Receipt
    {
        PurchaseDateUtc = purchaseDateUtc,
        Total = total,
        RawJson = payload.GetRawText()
    };
    db.Add(receipt);
    // map items if present
    try
    {
        var items = ticket.GetProperty("document").GetProperty("receipt").GetProperty("items");
        foreach (var i in items.EnumerateArray())
        {
            var name = i.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
            var quantity = i.TryGetProperty("quantity", out var q) ? (int)Math.Round(q.GetDecimal()) : 1;
            var price = i.TryGetProperty("price", out var p) ? p.GetDecimal() / 100m : 0m;
            receipt.Items.Add(new ReceiptItem { Name = name, Quantity = quantity, Price = price });
        }
    }
    catch { /* best-effort */ }

    await db.SaveChangesAsync(ct);
    return Results.Created($"/api/receipts/{receipt.Id}", receipt);
}).RequireAuthorization();

// Assign store and cashier metadata to an existing receipt
app.MapPost("/api/receipts/{id:guid}:assign-store", async (ReceiptsDbContext db, Guid id, AssignStoreRequest req, CancellationToken ct) =>
{
    var r = await db.Receipts.FindAsync(new object?[] { id }, ct);
    if (r is null) return Results.NotFound();
    r.StoreId = req.StoreId;
    r.BranchId = req.BranchId;
    r.CashierId = req.CashierId;
    r.Touch();
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

// Assign product id to an item by name match (simplified)
app.MapPost("/api/receipts/{id:guid}:assign-product", async (ReceiptsDbContext db, Guid id, AssignProductRequest req, CancellationToken ct) =>
{
    var r = await db.Receipts.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id, ct);
    if (r is null) return Results.NotFound();
    var item = r.Items.FirstOrDefault(i => i.Id == req.ReceiptItemId);
    if (item is null) return Results.NotFound();
    item.ProductId = req.ProductId;
    r.Touch();
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization();

app.Run();
