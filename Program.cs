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

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Set specific URL for the application
// 0.0.0.0 allows access from any network interface (localhost, LAN, WiFi)
builder.WebHost.UseUrls("http://0.0.0.0:5000");

var app = builder.Build();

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

// Auto-open browser when application starts (works for both Development and Production)
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStarted.Register(() =>
{
    // Open localhost on the server machine
    var url = "http://localhost:5000";
    
    try
    {
        Console.WriteLine($"🚀 Starting application at http://0.0.0.0:5000");
        Console.WriteLine($"📡 Server is accessible at:");
        Console.WriteLine($"   - Local: http://localhost:5000");
        Console.WriteLine($"   - LAN (Wired): http://100.100.100.145:5000");
        Console.WriteLine($"   - WiFi: http://192.168.190.171:5000");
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
