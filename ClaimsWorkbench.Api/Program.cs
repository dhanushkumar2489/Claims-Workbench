using System.Text.Json.Serialization;
using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ---------------------------------------------------------------
// Enums go over the wire as names ("UnderReview"), not numbers, matching the DB and the Angular models.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<ClaimService>();
builder.Services.AddScoped<ExposureService>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<CommunicationService>();
builder.Services.Configure<DocumentOptions>(builder.Configuration.GetSection(DocumentOptions.Section));
builder.Services.AddSingleton<CurrencyConverter>();
builder.Services.Configure<CurrencyOptions>(builder.Configuration.GetSection(CurrencyOptions.Section));
builder.Services.Configure<DashboardOptions>(builder.Configuration.GetSection(DashboardOptions.Section));

var connectionString = builder.Configuration.GetConnectionString("ClaimsWorkbench")
    ?? throw new InvalidOperationException("Connection string 'ClaimsWorkbench' is missing from appsettings.json.");

builder.Services.AddDbContext<ClaimsDbContext>(options => options.UseSqlServer(connectionString));

var app = builder.Build();

// ---- Startup check (read-only) ------------------------------------------------
// The app never creates the database. If it can't connect, say how to fix it instead of failing later.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClaimsDbContext>();
    if (!await db.Database.CanConnectAsync())
    {
        app.Logger.LogWarning(
            "Cannot connect to the ClaimsWorkbench database. If this is the first run, create it with " +
            "'database\\setup-db.cmd' from the repo root, then restart the API. Requests that need the database will fail until then.");
    }
}

// ---- HTTP pipeline ------------------------------------------------------------
app.MapControllers();

app.Run();
