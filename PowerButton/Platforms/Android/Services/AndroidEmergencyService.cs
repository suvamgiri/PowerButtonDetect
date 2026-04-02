using Android.Content;
using Android.OS;
using PowerButton.Service;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PowerButton.Platforms.Android.Services
{
    public class AndroidEmergencyService : IEmergencyService
    {
        public bool IsRunning => EmergencyForegroundService.IsRunning;

        public void StartEmergency()
        {
            try
            {
                var context = global::Android.App.Application.Context;
                var intent = new Intent(context, typeof(EmergencyForegroundService));

                if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                    context.StartForegroundService(intent);
                else
                    context.StartService(intent);
            }
            catch (Java.Lang.IllegalStateException ex)
            {
                // ✅ Android 12+: app is in background, cannot start foreground service
                global::Android.Util.Log.Error("AndroidEmergencyService", $"Cannot start service from background: {ex.Message}");
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("AndroidEmergencyService", $"StartEmergency failed: {ex.Message}");
            }
        }

        public void StopEmergency()
        {
            // ✅ Fix #3: only stop if actually running
            if (!IsRunning) return;

            try
            {
                var context = global::Android.App.Application.Context;
                var intent = new Intent(context, typeof(EmergencyForegroundService));
                context.StopService(intent);
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("AndroidEmergencyService", $"StopEmergency failed: {ex.Message}");
            }
        }
    }
}
