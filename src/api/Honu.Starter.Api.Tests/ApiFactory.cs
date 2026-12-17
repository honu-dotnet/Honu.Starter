using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Honu.Starter.Api.Tests;

/// <summary>
/// The api in memory with its own SQLite database (a temporary file, created and seeded at startup like app.db),
/// so tests neither touch nor depend on the local database. One database per test class.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseFile = Path.Combine(Path.GetTempPath(), $"honu-starter-{Guid.NewGuid():N}.db");

    public const string ServiceRoot = "odata/app/";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:App", $"Data Source={_databaseFile};Pooling=False");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        File.Delete(_databaseFile);
    }
}
