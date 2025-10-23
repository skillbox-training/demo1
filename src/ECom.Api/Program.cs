using ECom.Infrastructure;
using FluentValidation.AspNetCore;
using MediatR;
using ECom.Application.Categories.Commands;
using ECom.Application.Categories.Queries;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateCategory).Assembly));
builder.Services.AddFluentValidationAutoValidation();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapPost("/api/categories", async (CreateCategory command, ISender sender) =>
{
    var result = await sender.Send(command);
    return Results.Created($"/api/categories/{result.Id}", result);
});

app.MapPut("/api/categories/{id:guid}", async (Guid id, UpdateCategory body, ISender sender) =>
{
    var command = body with { Id = id };
    var result = await sender.Send(command);
    return Results.Ok(result);
});

app.MapDelete("/api/categories/{id:guid}", async (Guid id, ISender sender) =>
{
    await sender.Send(new DeleteCategory(id));
    return Results.NoContent();
});

app.MapGet("/api/categories/{id:guid}", async (Guid id, ISender sender) =>
{
    var result = await sender.Send(new GetCategoryById(id));
    return result is null ? Results.NotFound() : Results.Ok(result);
});

app.MapGet("/api/categories", async (ISender sender) =>
{
    var result = await sender.Send(new ListCategories());
    return Results.Ok(result);
});

app.Run();

// removed
