using AuctionWorker;
using AuctionWorker.Services;
using Bidding.Infrastructure;
using Billing.Infrastructure;
using BuildingBlocks.Contracts.Events;
using BuildingBlocks.Infrastructure.Extensions;
using BuildingBlocks.Infrastructure.Messaging;
using BuildingBlocks.Infrastructure.Options;
using Catalog.Infrastructure;
using Identity.Infrastructure;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((_, lc) => lc.ConfigurePlatformSerilog("auction-worker"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection(RabbitMqOptions.SectionName));
builder.Services.AddSingleton<IEventBus, RabbitMqEventBus>();

builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddCatalogModule(builder.Configuration);
builder.Services.AddBiddingModule(builder.Configuration);
builder.Services.AddBillingModule(builder.Configuration);

builder.Services.AddScoped<AuctionClosingProcessor>();
builder.Services.AddHostedService<AuctionLifecycleWorker>();

var host = builder.Build();
await host.RunAsync();
