using Android.App;
using Android.Content.PM;
using Android.OS;

namespace FocusLog;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);

		if (Window is null)
		{
			return;
		}

		// Match the system bars to the dark theme so the bottom tab bar and status bar blend in.
		// Android 15+ enforces edge-to-edge and ignores these colors.
		if (!OperatingSystem.IsAndroidVersionAtLeast(35))
		{
			Window.SetStatusBarColor(Android.Graphics.Color.ParseColor("#111318"));
			Window.SetNavigationBarColor(Android.Graphics.Color.ParseColor("#1A1F2B"));
		}

		var controller = AndroidX.Core.View.WindowCompat.GetInsetsController(Window, Window.DecorView);
		controller.AppearanceLightStatusBars = false;
		controller.AppearanceLightNavigationBars = false;
	}
}
