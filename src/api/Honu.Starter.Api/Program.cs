using Honu.Starter.Api.Data;
using Honu.Starter.Api.Model;
using Microsoft.EntityFrameworkCore;

// The model (src/api/Honu.Starter.Api.Model, generated from model.blueprint.yaml) published as the OData service
// "app" at odata/app: every DbSet of AppDbContext is an entity set with GET/POST/PATCH/PUT/DELETE,
// navigation properties and $ref links. See https://github.com/honu-dotnet/Honu.OData/wiki

var builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("App") is { Length: > 0 } value
    ? value
    : throw new InvalidOperationException("Connection string 'App' is missing (appsettings.json).");

builder.Services
    .AddControllers()
    .AddHonuOData(odata => odata
        .AddEntityFrameworkService<AppDbContext>("app", db => db.UseSqlite(connectionString), s =>
        {
            s.RoutePrefix = "odata/app";
        }),
        // dates are stored without a time zone; UTC keeps them the same day wherever the service runs
        options => options.TimeZone = TimeZoneInfo.Utc);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    bool databaseCreated = db.Database.EnsureCreated();
    DatabaseInitializer.Seed(db, databaseCreated);

    app.Logger.LogInformation("OData service app: odata/app, database created: {Created}.", databaseCreated);
}

app.UseRouting();
app.MapControllers();

app.Run();

/// <summary>Entry point marker for <c>WebApplicationFactory&lt;Program&gt;</c> in tests.</summary>
public partial class Program;
