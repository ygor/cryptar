using Cryptar.Frontend;
using Cryptar.Frontend.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Configure HttpClient for backend API (optional for future use)
builder.Services.AddScoped(sp => new HttpClient 
{ 
    BaseAddress = new Uri(builder.Configuration["BackendUrl"] ?? "http://localhost:5100") 
});

// Register SignalR Hub Connection
builder.Services.AddScoped<ArbitrageHubConnection>();

// Feature 002 (Phase 4): Register view state service
builder.Services.AddScoped<ViewStateService>();

// Register configuration service for dynamic filters
builder.Services.AddScoped<ConfigService>();

// Register spread history service for sparklines
builder.Services.AddSingleton<SpreadHistoryService>();

// Register threshold event service
builder.Services.AddSingleton<ThresholdEventService>();

// Configure Logging
builder.Logging.SetMinimumLevel(LogLevel.Information);
builder.Logging.AddFilter("Microsoft.AspNetCore.SignalR", LogLevel.Information);
builder.Logging.AddFilter("Microsoft.AspNetCore.Http.Connections", LogLevel.Information);

await builder.Build().RunAsync();
