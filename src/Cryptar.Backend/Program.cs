using Cryptar.Backend.Configuration;
using Cryptar.Backend.Exchanges;
using Cryptar.Backend.HealthChecks;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Middleware;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using Serilog;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .AddJsonFile("appsettings.json")
        .Build())
    .CreateLogger();

try
{
    Log.Information("Starting Cryptar Backend");

    var builder = WebApplication.CreateBuilder(args);

    // Use Serilog
    builder.Host.UseSerilog();

    // Feature 002 (T029 + Phase 15): Register configuration loader for dynamic multi-exchange support
    builder.Services.AddSingleton<ExchangeConfigurationLoader>();

    // Register exchange clients as singletons
    builder.Services.AddSingleton<KrakenWebSocketClient>();
    builder.Services.AddSingleton<CoinbaseWebSocketClient>();
    builder.Services.AddSingleton<BitvvoWebSocketClient>(); // Feature 002 (T031): Bitvavo adapter

    // Register services
    builder.Services.AddSingleton<PriceAggregationService>();
    builder.Services.AddSingleton<OpportunityDetectionService>();
    builder.Services.AddSingleton<OpportunityHistory>(sp => new OpportunityHistory(10));
    builder.Services.AddSingleton<SignalRThrottleService>();
    builder.Services.AddSingleton<ExchangeHealthService>(); // Feature 002 (T033): Health tracking
builder.Services.AddSingleton<CostCalculationService>(); // Comprehensive cost calculation (NAI model)
    builder.Services.AddSingleton<OrderbookAggregationService>(); // Feature 003 (T015): Orderbook aggregation

    // Register health checks
    builder.Services.AddHealthChecks()
        .AddCheck<ExchangeHealthCheck>("exchanges");

    // Configure SignalR
    builder.Services.AddSignalR();

    // Configure API Controllers
    builder.Services.AddControllers();

    // Configure CORS for Blazor frontend
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("BlazorPolicy", policy =>
        {
            policy.WithOrigins("http://localhost:5101", "https://localhost:5101")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    // Configure background services (no batching - immediate broadcast for lowest latency)
    builder.Services.AddHostedService<ExchangeConnectionService>();
    builder.Services.AddHostedService<OpportunityBroadcastService>();

    var app = builder.Build();

    // Configure the HTTP request pipeline
    app.UseCorrelationId();
    app.UseSerilogRequestLogging();

    app.UseCors("BlazorPolicy");

    // Map API Controllers
    app.MapControllers();

    // Map SignalR hub
    app.MapHub<ArbitrageHub>("/arbitrageHub");

    // Map health check endpoint
    app.MapHealthChecks("/health");

    Log.Information("Cryptar Backend started successfully");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
