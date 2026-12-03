using Bidding.Infrastructure;
using Bidding.Infrastructure.Persistence;
using Billing.Infrastructure;
using Billing.Infrastructure.Persistence;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Infrastructure.Extensions;
using BuildingBlocks.Infrastructure.Messaging;
using BuildingBlocks.Infrastructure.Options;
using Catalog.Infrastructure;
using Catalog.Infrastructure.Persistence;
using CoreApi.Middleware;
using CoreApi.Seeding;
using Identity.Infrastructure;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.FileProviders;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, lc) => lc.ConfigurePlatformSerilog("core-api"));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<IEventBus, RabbitMqEventBus>();

builder.Services.AddSharedJwtAuthentication(builder.Configuration);
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddBiddingModule(builder.Configuration);
builder.Services.AddBillingModule(builder.Configuration);

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:4200"];

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await identityDb.Database.ExecuteSqlRawAsync($"CREATE SCHEMA IF NOT EXISTS {IdentityDbContext.SchemaName};");
    var identityCreator = identityDb.GetService<IRelationalDatabaseCreator>();
    try
    {
        await identityCreator.CreateTablesAsync();
    }
    catch
    {
        // Tables already exist from an earlier startup.
    }

    var catalogDb = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    await catalogDb.Database.ExecuteSqlRawAsync($"CREATE SCHEMA IF NOT EXISTS {CatalogDbContext.SchemaName};");
    var catalogCreator = catalogDb.GetService<IRelationalDatabaseCreator>();
    try
    {
        await catalogCreator.CreateTablesAsync();
    }
    catch
    {
        // Tables already exist from an earlier startup.
    }

    await CatalogSeeder.SeedCategoriesAsync(catalogDb);

    var biddingDb = scope.ServiceProvider.GetRequiredService<BiddingDbContext>();
    await biddingDb.Database.ExecuteSqlRawAsync($"CREATE SCHEMA IF NOT EXISTS {BiddingDbContext.SchemaName};");
    var biddingCreator = biddingDb.GetService<IRelationalDatabaseCreator>();
    try
    {
        await biddingCreator.CreateTablesAsync();
    }
    catch
    {
        // Tables already exist from an earlier startup.
    }

    var billingDb = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
    await billingDb.Database.ExecuteSqlRawAsync($"CREATE SCHEMA IF NOT EXISTS {BillingDbContext.SchemaName};");
    var billingCreator = billingDb.GetService<IRelationalDatabaseCreator>();
    try
    {
        await billingCreator.CreateTablesAsync();
    }
    catch
    {
        // Tables already exist from an earlier startup.
    }

    if (app.Environment.IsDevelopment())
    {
        await DevelopmentDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}

var configuredUploadsRoot = app.Configuration["Uploads:RootPath"];
var uploadsRoot = string.IsNullOrWhiteSpace(configuredUploadsRoot)
    ? Path.Combine(app.Environment.ContentRootPath, "uploads")
    : configuredUploadsRoot;
Directory.CreateDirectory(uploadsRoot);

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

/// <summary>
/// Entry point marker for WebApplicationFactory integration tests.
/// </summary>
public partial class Program;
