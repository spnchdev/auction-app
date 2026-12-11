using BuildingBlocks.Infrastructure.Extensions;
using BuildingBlocks.Infrastructure.Options;
using NotificationService.Hubs;
using NotificationService.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, lc) => lc.ConfigurePlatformSerilog("notification-service"));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSharedJwtAuthentication(builder.Configuration, supportSignalRQueryToken: true);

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

builder.Services.AddSignalR();
builder.Services.AddHealthChecks();
builder.Services.AddHostedService<RabbitMqNotificationConsumer>();

var app = builder.Build();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapHub<AuctionHub>("/hubs/auction");

await app.RunAsync();
