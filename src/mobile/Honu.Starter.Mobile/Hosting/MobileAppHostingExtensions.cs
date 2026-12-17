using Honu.Maui.EntityFlow;
using Honu.Starter.Mobile;
using Microsoft.Extensions.DependencyInjection;
using PanoramicData.OData.Client;

namespace Microsoft.Maui.Hosting;

/// <summary>
/// Everything of the app except navigation (registered by MauiProgram, and by the contract test the same way):
/// the OData client, the generated stores (ViewModels/AppEntityStores.g.cs) and providers (Pages/AppScreens.g.cs).
/// </summary>
public static class MobileAppHostingExtensions
{
    /// <summary>
    /// The OData service of src/api/Honu.Starter.Api. The Android emulator reaches the computer's localhost as 10.0.2.2.
    /// </summary>
#if ANDROID
    public const string ServiceUrl = "http://10.0.2.2:5100/odata/app/";
#else
    public const string ServiceUrl = "http://localhost:5100/odata/app/";
#endif

    public static MauiAppBuilder UseMobileApp(this MauiAppBuilder builder)
    {
        builder.Services.AddSingleton<IEntityFlowErrorHandler, AppErrorHandler>();
        builder.Services.AddAppEntityStores();

        return builder
            .UseHonuToolbar()
            .UseHonuEntityFlowOData(_ => new ODataClient(new ODataClientOptions { BaseUrl = ServiceUrl }))
            .UseHonuEntityFlow(options =>
            {
                options.AddAppProviders();
                options.AddToolbarItemEnabled = true;
            });
    }
}
