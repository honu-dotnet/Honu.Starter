using Honu.Maui.EntityFlow;
using Honu.Starter.Mobile;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PanoramicData.OData.Client;

namespace Microsoft.Maui.Hosting;

/// <summary>
/// Everything of the app except navigation (registered by MauiProgram, and by the contract test the same way):
/// the OData client, the generated stores (ViewModels/AppEntityStores.g.cs) and providers (Pages/AppScreens.g.cs).
/// </summary>
public static class MobileAppHostingExtensions
{
    public static MauiAppBuilder UseMobileApp(this MauiAppBuilder builder)
    {
        string serviceUrl = ReadServiceUrl(builder);

        builder.Services.AddSingleton<IEntityFlowErrorHandler, AppErrorHandler>();
        builder.Services.AddAppEntityStores();

        return builder
            .UseHonuToolbar()
            .UseHonuEntityFlowOData(_ => new ODataClient(new ODataClientOptions { BaseUrl = serviceUrl }))
            .UseHonuEntityFlow(options =>
            {
                options.AddAppProviders();
                options.AddToolbarItemEnabled = true;
            });
    }

    /// <summary>The service address from appsettings.json; the value for the platform, when there is one, wins.</summary>
    private static string ReadServiceUrl(MauiAppBuilder builder)
    {
        using var settings = typeof(MobileAppHostingExtensions).Assembly.GetManifestResourceStream("appsettings.json")!;
        builder.Configuration.AddJsonStream(settings);

        return (OperatingSystem.IsAndroid() ? builder.Configuration["Android:ServiceUrl"] : null)
            ?? builder.Configuration["ServiceUrl"]
            ?? throw new InvalidOperationException("ServiceUrl is missing (appsettings.json).");
    }
}
