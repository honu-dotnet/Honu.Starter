using Android.App;
using Android.Content.PM;
using Android.OS;

// Android 17 blocks the local network, and so the service on your computer (10.0.2.2 from the emulator), until the user
// allows it. Development only; remove the two #if DEBUG when the service of your released app is on a local network.
#if DEBUG
[assembly: UsesPermission("android.permission.ACCESS_LOCAL_NETWORK")]
#endif

namespace Honu.Starter.Mobile;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
#if DEBUG
    private const string LocalNetwork = "android.permission.ACCESS_LOCAL_NETWORK";

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (OperatingSystem.IsAndroidVersionAtLeast(37) && CheckSelfPermission(LocalNetwork) != Permission.Granted)
        {
            RequestPermissions([LocalNetwork], 0);
        }
    }
#endif
}
