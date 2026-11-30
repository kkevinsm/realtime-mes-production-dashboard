using CentralizedDashboard.Components;
using CentralizedDashboard.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<CentralizedDashboard.Services.MesinService>();
builder.Services.AddSingleton<CentralizedDashboard.Services.ShiftConfigService>(); // Singleton for shared shift configuration

// Services untuk Line A
builder.Services.AddScoped<CentralizedDashboard.Services.ShiftAccumulationService>();
builder.Services.AddScoped<CentralizedDashboard.Services.AccumulationHistoryService>();

// Services untuk Line B
builder.Services.AddScoped<CentralizedDashboard.Services.ShiftAccumulationServiceB>();
builder.Services.AddScoped<CentralizedDashboard.Services.AccumulationHistoryServiceB>();

builder.Services.AddScoped<CentralizedDashboard.Services.ExcelService>();
builder.Services.AddScoped<CentralizedDashboard.Services.ExcelDetailService>();

// Background service untuk auto-update accumulation Line A
builder.Services.AddHostedService<CentralizedDashboard.Services.ShiftAccumulationBackgroundService>();

// Background service untuk auto-update accumulation Line B
builder.Services.AddHostedService<CentralizedDashboard.Services.ShiftAccumulationBackgroundServiceB>();

// Background service untuk simulasi data dummy (portfolio/demo)
builder.Services.AddHostedService<CentralizedDashboard.Services.DummySimulationBackgroundService>();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Set specific URL for the application (supports PORT env var for cloud platforms)
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}
else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls("http://0.0.0.0:5000");
}

var app = builder.Build();

// Ensure database tables & initial dummy data exist (auto-init for cloud/Railway)
CentralizedDashboard.Services.DatabaseInitializer.EnsureInitialized(app.Configuration);

// Initialize ShiftConfigService (load shifts from database)
using (var scope = app.Services.CreateScope())
{
    var shiftConfigService = scope.ServiceProvider.GetRequiredService<CentralizedDashboard.Services.ShiftConfigService>();
    shiftConfigService.LoadShiftsFromDatabase();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Auto-open browser when application starts (only outside Docker containers)
var isContainer = string.Equals(Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"), "true", StringComparison.OrdinalIgnoreCase);
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStarted.Register(() =>
{
    var url = "http://localhost:5000";
    if (isContainer)
    {
        Console.WriteLine("🚀 Simulation Dashboard running inside container.");
        return;
    }

    try
    {
        Console.WriteLine($"🚀 Starting application at http://0.0.0.0:5000");
        Console.WriteLine($"🌐 Opening browser automatically...");
        
        var psi = new System.Diagnostics.ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true
        };
        System.Diagnostics.Process.Start(psi);
        
        Console.WriteLine($"✅ Browser opened successfully!");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️ Failed to open browser: {ex.Message}");
        Console.WriteLine($"📋 Please manually open: {url}");
    }
});

app.Run();
