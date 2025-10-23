using System.Reflection;
using AutoMapper;
using ECom.Application.Abstractions;
using ECom.Application.Categories.Mapping;
using ECom.Infrastructure.Persistence;
using ECom.Infrastructure.Repositories;
using ECom.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ECom.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
        {
            var conn = configuration.GetConnectionString("Default");
            options.UseNpgsql(conn);
        });

        services.AddScoped<ICategoryRepository, CategoryRepository>();

        services.AddSingleton<ICategoryEventPublisher, KafkaCategoryEventPublisher>();

        services.AddAutoMapper(cfg =>
        {
            cfg.AddProfile<CategoryMappingProfile>();
        }, new List<Assembly>());

        return services;
    }
}
