using Honu.Maui.EntityFlow;
using Honu.Starter.Mobile.Model;
using Microsoft.Extensions.DependencyInjection;

namespace Honu.Starter.Mobile.Tests;

/// <summary>
/// Fails when the generated screens do not fit together: an entity without provider or store, a shared store, a page
/// bound to the wrong view model, a page that throws while it is built. Uses the app's own registration (as MauiProgram)
/// and the app's resources. Needs no running service: nothing is loaded.
/// </summary>
public sealed class DomainContractTests
{
    [Fact]
    public void Every_entity_is_wired_for_EntityFlow()
    {
        var services = MauiApp.CreateBuilder()
            .UseHonuNavigation(options => options.UseShell())
            .UseMobileApp()
            .Build()
            .Services;

        // Application resources for the pages; the app is created, not started.
        _ = new App(services.GetRequiredService<IEntityFlowNavigator>());

        var report = EntityFlowContract.Verify(services, options => options
            .RequireProvidersFor(typeof(Machine).Assembly)
            .IgnoreEntitiesWithoutScreens());

        Assert.True(report.IsValid, report.ToString());
    }
}
