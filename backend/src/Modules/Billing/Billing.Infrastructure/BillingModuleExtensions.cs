using Billing.Application.Abstractions;
using Billing.Application.Services;
using Billing.Application.Validators;
using Billing.Contracts;
using Billing.Infrastructure.Gateway;
using Billing.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Billing.Infrastructure;

/// <summary>
/// Registers Billing module services, EF Core DbContext, and simulated payment gateway.
/// </summary>
public static class BillingModuleExtensions
{
    public static IServiceCollection AddBillingModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection is missing.");

        services.AddDbContext<BillingDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", BillingDbContext.SchemaName)));

        services.AddScoped<IBillingRepository, BillingRepository>();
        services.AddSingleton<IPaymentGatewayClient, SimulatedPaymentGatewayClient>();
        services.AddValidatorsFromAssemblyContaining<PayInvoiceRequestValidator>();
        services.AddScoped<BillingService>();
        services.AddScoped<IBillingInvoiceContract>(sp => sp.GetRequiredService<BillingService>());

        return services;
    }
}
