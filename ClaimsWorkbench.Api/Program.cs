using ClaimsWorkbench.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---- Services ---------------------------------------------------------------
builder.Services.AddControllers();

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
