using Catalog.Application.Abstractions;
using Catalog.Application.Services;
using Catalog.Application.Validators;
using Catalog.Contracts;
using Catalog.Infrastructure.Persistence;
using Catalog.Infrastructure.Services;
using Catalog.Infrastructure.Storage;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Catalog.Infrastructure;

/// <summary>
/// Registers Catalog module services, EF Core DbContext, and media storage.
/// </summary>
public static class CatalogModuleExtensions
{
    public static IServiceCollection AddCatalogModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");

        services.AddDbContext<CatalogDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", CatalogDbContext.SchemaName)));

        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<IImageStorageService, LocalDiskImageStorageService>();
        services.AddScoped<ICatalogLotContract, CatalogLotContract>();

        services.AddValidatorsFromAssemblyContaining<CreateLotRequestValidator>();
        services.AddScoped<CategoryService>();
        services.AddScoped<LotService>();

        return services;
    }
}
