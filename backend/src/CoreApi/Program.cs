using Bidding.Infrastructure;
using Bidding.Infrastructure.Persistence;
using Billing.Infrastructure;
using Billing.Infrastructure.Persistence;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure.Extensions;
using BuildingBlocks.Infrastructure.Messaging;
using BuildingBlocks.Infrastructure.Options;
using Catalog.Infrastructure;
using Catalog.Infrastructure.Persistence;
using CoreApi.Middleware;
using CoreApi.Seeding;
using Identity.Infrastructure;
using Identity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.FileProviders;
using Npgsql;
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
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(kvp => kvp.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value!.Errors
                    .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                    .ToArray());

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation Failed",
            Detail = string.Join(" ", errors.SelectMany(kvp => kvp.Value)),
            Type = "https://auction-platform.local/errors/validation-error",
            Instance = context.HttpContext.Request.Path
        };
        problem.Extensions["code"] = ErrorCodes.ValidationError;
        problem.Extensions["errors"] = errors;

        return new BadRequestObjectResult(problem)
        {
            ContentTypes = { "application/problem+json" }
        };
    };
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await EnsureModuleSchemaAsync(scope.ServiceProvider.GetRequiredService<IdentityDbContext>(), IdentityDbContext.SchemaName);
    var catalogDb = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    await EnsureModuleSchemaAsync(catalogDb, CatalogDbContext.SchemaName);
    await catalogDb.Database.ExecuteSqlRawAsync(
        "CREATE INDEX IF NOT EXISTS ix_lots_fts ON catalog.lots USING GIN (to_tsvector('simple', title || ' ' || description));");
    await CatalogSeeder.SeedCategoriesAsync(catalogDb);

    await EnsureModuleSchemaAsync(scope.ServiceProvider.GetRequiredService<BiddingDbContext>(), BiddingDbContext.SchemaName);
    await EnsureModuleSchemaAsync(scope.ServiceProvider.GetRequiredService<BillingDbContext>(), BillingDbContext.SchemaName);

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

static async Task EnsureModuleSchemaAsync(DbContext db, string schemaName)
{
    await db.Database.ExecuteSqlRawAsync($"CREATE SCHEMA IF NOT EXISTS {schemaName};");
    var creator = db.GetService<IRelationalDatabaseCreator>();
    try
    {
        await creator.CreateTablesAsync();
    }
    catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.DuplicateTable)
    {
        // Tables already exist from an earlier startup.
    }
}

/// <summary>
/// Entry point marker for WebApplicationFactory integration tests.
/// </summary>
public partial class Program;
