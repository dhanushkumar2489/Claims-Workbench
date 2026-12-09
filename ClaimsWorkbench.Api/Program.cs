using System.Diagnostics;
using System.Text.Json.Serialization;
using ClaimsWorkbench.Api.Data;
using ClaimsWorkbench.Api.Middleware;
using ClaimsWorkbench.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ---------------------------------------------------------------
// Enums go over the wire as names ("UnderReview"), not numbers, matching the DB and the Angular models.
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Error handling: every error response is ProblemDetails (application/problem+json) with a traceId.
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
    ctx.ProblemDetails.Extensions.TryAdd("traceId", Activity.Current?.Id ?? ctx.HttpContext.TraceIdentifier));
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// CORS: only the Angular dev server (or whatever Cors:AllowedOrigins lists) may call the API from a browser.
const string FrontendCors = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddPolicy(FrontendCors, p => p
    .WithOrigins(allowedOrigins)
    .WithMethods("GET", "POST", "PATCH")
    .AllowAnyHeader()
    .WithExposedHeaders("Content-Disposition")));   // lets Angular read the download file name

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

// ---- HTTP pipeline (order matters) ----------------------------------------------
app.UseExceptionHandler();   // 1. catch anything thrown below -> GlobalExceptionHandler -> ProblemDetails
app.UseStatusCodePages();    // 2. bodiless 4xx/5xx (e.g. unknown route 404, 405) -> ProblemDetails too
app.UseCors(FrontendCors);   // 3. CORS headers, including on error responses

app.MapControllers();

app.Run();
