using Microsoft.EntityFrameworkCore;
using XauForexSignals.Data;
using XauForexSignals.Services;
using XauForexSignals.Hubs;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Add Entity Framework
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add SignalR
builder.Services.AddSignalR();

// Add custom services
builder.Services.AddScoped<IMql5Service, Mql5Service>();
builder.Services.AddScoped<ITradingSignalService, TradingSignalService>();
builder.Services.AddScoped<IMarketDataService, MarketDataService>();
builder.Services.AddScoped<IBacktestService, BacktestService>();

// Add hosted services for background tasks
builder.Services.AddHostedService<PriceUpdateService>();
builder.Services.AddHostedService<SignalGenerationService>();

// Add configuration objects
builder.Services.Configure<MQL5Settings>(
    builder.Configuration.GetSection("MQL5Settings"));
builder.Services.Configure<TradingSettings>(
    builder.Configuration.GetSection("TradingSettings"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// Map controllers
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Map API controllers
app.MapControllerRoute(
    name: "api",
    pattern: "api/{controller}/{action=Index}/{id?}");

// Map SignalR hubs
app.MapHub<TradingHub>("/tradingHub");
app.MapHub<PriceHub>("/priceHub");

// Ensure database is created
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    context.Database.EnsureCreated();
}

app.Run();
