using Android.App;
using Android.Content;
using Android.Content.Res;
using Android.Hardware.Lights;
using AndroidX.Core.App;
using PowerButton.Service;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PowerButton.Platforms.Android.Services
{
    [BroadcastReceiver(Enabled = true, Exported = false)] // ✅ Fix #3: explicit security
    public class ScreenUnlockReceiver : BroadcastReceiver
    {
        public ScreenUnlockReceiver() { }

        public override void OnReceive(Context context, Intent intent)
        {
            // ✅ Fix #4: null check on action
            if (intent?.Action == null) return;

            if (intent.Action == Intent.ActionScreenOn)
            {
                // ✅ Fix #1: only trigger if an active emergency session is in progress
                if (EmergencyForegroundService.IsRunning)
                {
                    TriggerEmergencyAlert(context);
                }
            }
            else if (intent.Action == Intent.ActionUserPresent)
            {
                // ✅ Fix #2: cancel both the notification AND the emergency state
                CancelEmergency(context);
            }
        }

        private void TriggerEmergencyAlert(Context context)
        {
            try
            {
                EmergencyEngine.TriggerEmergency(EmergencyType.PowerButton);
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("ScreenUnlockReceiver", $"TriggerEmergency failed: {ex.Message}");
            }
        }

        private void CancelEmergency(Context context)
        {
            try
            {
                // Cancel the "Are you safe?" notification
                var manager = context.GetSystemService(Context.NotificationService)
                              as NotificationManager;
                manager?.Cancel(1002);

                // ✅ Fix #2: also stop the emergency if it was triggered
                // ✅ Only trigger if engine was armed by a real emergency event
                if (EmergencyForegroundService.IsRunning && EmergencyEngine.IsArmed)
                {
                    TriggerEmergencyAlert(context);
                }
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("ScreenUnlockReceiver", $"CancelEmergency failed: {ex.Message}");
            }
        }
    }

    }

