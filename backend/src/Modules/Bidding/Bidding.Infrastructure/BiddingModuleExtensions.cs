using Bidding.Application.Abstractions;
using Bidding.Application.Services;
using Bidding.Application.Validators;
using Bidding.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bidding.Infrastructure;

/// <summary>
/// Registers Bidding module services and EF Core DbContext.
/// </summary>
public static class BiddingModuleExtensions
{
    public static IServiceCollection AddBiddingModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");

        services.AddDbContext<BiddingDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", BiddingDbContext.SchemaName)));

        services.AddScoped<IBiddingRepository, BiddingRepository>();
        services.AddValidatorsFromAssemblyContaining<PlaceBidRequestValidator>();
        services.AddScoped<BiddingService>();

        return services;
    }
}
