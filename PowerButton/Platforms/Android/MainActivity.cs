using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;

namespace PowerButton
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            RequestNotificationPermissionIfNeeded();
        }

        private void RequestNotificationPermissionIfNeeded()
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
            {
                if (ActivityCompat.CheckSelfPermission(this,
                    Android.Manifest.Permission.PostNotifications)
                    != Android.Content.PM.Permission.Granted)
                {
                    ActivityCompat.RequestPermissions(this,
                        new[] { Android.Manifest.Permission.PostNotifications },
                        1001);
                }
            }
        }
    }
}
