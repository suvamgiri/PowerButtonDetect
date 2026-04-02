using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using PowerButton.Service;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AndroidService = Android.App.Service;
using AndroidLog = Android.Util.Log;
namespace PowerButton.Platforms.Android.Services
{
    [Service(ForegroundServiceType = global::Android.Content.PM.ForegroundService.TypeLocation)] // ✅ Fix #1: match manifest
    public class EmergencyForegroundService : AndroidService
    {
        private const string CHANNEL_ID = "emergency_channel";
        private const int FOREGROUND_NOTIFICATION_ID = 1001;
        private const int ALERT_NOTIFICATION_ID = 1002;

        private bool _isRunning = false;
        private Thread _workerThread;
        private ScreenUnlockReceiver _unlockReceiver;

        public static bool IsRunning { get; private set; }

        public override IBinder OnBind(Intent intent) => null;

        public override StartCommandResult OnStartCommand(Intent intent, StartCommandFlags flags, int startId)
        {
            try
            {
                CreateNotificationChannel();
                StartForeground(FOREGROUND_NOTIFICATION_ID, BuildForegroundNotification());
                IsRunning = true;
                RegisterUnlockReceiver();
                StartWorkerLoop();
            }
            catch (Exception ex)
            {
                global::Android.Util.Log.Error("EmergencyService", ex.ToString());
                StopSelf();
            }

            return StartCommandResult.Sticky;
        }

        private void StartWorkerLoop()
        {
            if (_workerThread != null && _workerThread.IsAlive) return; // ✅ Fix #6: prevent duplicate threads

            _isRunning = true;
            _workerThread = new Thread(() =>
            {
                while (_isRunning)
                {
                    Thread.Sleep(60000);
                    if (!_isRunning) break;

                    if (!IsScreenOn())
                    {
                        SendAreYouSafeNotification();
                    }
                }
            });
            _workerThread.IsBackground = true;
            _workerThread.Start();
        }

        // ─── Screen Check ─────────────────────────────────────────────

        private bool IsScreenOn()
        {
            var pm = GetSystemService(PowerService) as PowerManager;
            return pm?.IsInteractive ?? true;
        }

        // ─── Notifications ────────────────────────────────────────────

        private void SendAreYouSafeNotification()
        {
            // ✅ Fix #2: build a real PendingIntent for full-screen display
            var intent = new Intent(this, typeof(EmergencyAlertActivity));
            intent.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);

            var pendingIntent = PendingIntent.GetActivity(
                this, 0, intent,
                PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

            var notification = new NotificationCompat.Builder(this, CHANNEL_ID)
                .SetContentTitle("🚨 Emergency Alert")
                .SetContentText("Are you safe?")
                .SetSmallIcon(Resource.Drawable.abc_ic_menu_overflow_material)
                .SetPriority(NotificationCompat.PriorityMax)
                .SetCategory(NotificationCompat.CategoryAlarm)
                .SetAutoCancel(true)
                .SetVisibility(NotificationCompat.VisibilityPublic)
                .SetFullScreenIntent(pendingIntent, true) // ✅ real intent now
                .Build();

            var manager = GetSystemService(NotificationService) as NotificationManager;
            manager?.Notify(ALERT_NOTIFICATION_ID, notification);
        }

        private void CancelAlertNotification()
        {
            var manager = GetSystemService(NotificationService) as NotificationManager;
            manager?.Cancel(ALERT_NOTIFICATION_ID);
        }

        private Notification BuildForegroundNotification()
        {
            return new NotificationCompat.Builder(this, CHANNEL_ID)
                .SetContentTitle("Emergency System Active")
                .SetContentText("Monitoring in background...")
                .SetSmallIcon(Resource.Drawable.abc_ic_menu_overflow_material)
                .SetOngoing(true)
                .SetPriority(NotificationCompat.PriorityMin)
                .Build();
        }

        private void CreateNotificationChannel()
        {
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                var channel = new NotificationChannel(
                    CHANNEL_ID,
                    "Emergency Service",
                    NotificationImportance.High)
                {
                    Description = "Emergency monitoring system"
                };
                channel.EnableVibration(true);
                channel.SetShowBadge(true);

                var manager = GetSystemService(NotificationService) as NotificationManager;
                manager?.CreateNotificationChannel(channel);
            }
        }

        // ─── Full Screen Emergency ────────────────────────────────────

        public static void TriggerFullScreenEmergency(EmergencyType cause)
        {
            var context = global::Android.App.Application.Context;

            try
            {
                // ✅ Fix #5: trigger even when locked — that's when emergencies happen
                var intent = new Intent(context, typeof(EmergencyAlertActivity));
                intent.SetFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
                intent.PutExtra("emergency_cause", cause.ToString());

                var pendingIntent = PendingIntent.GetActivity(
                    context, 0, intent,
                    PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

                var notification = new NotificationCompat.Builder(context, "emergency_channel")
                    .SetContentTitle("🚨 Emergency Alert!")
                    .SetContentText($"Alert: {cause}")
                    .SetSmallIcon(Resource.Drawable.abc_ic_menu_overflow_material)
                    .SetPriority(NotificationCompat.PriorityMax)
                    .SetCategory(NotificationCompat.CategoryCall)
                    .SetFullScreenIntent(pendingIntent, true)
                    .SetAutoCancel(false)
                    .SetOngoing(true)
                    .Build();

                var manager = context.GetSystemService(NotificationService) as NotificationManager;
                manager?.Notify(9999, notification);
            }
            catch (Exception ex)
            {
                AndroidLog.Error("EmergencyService", $"TriggerFullScreen error: {ex.Message}");
            }
        }

        // ─── Unlock Receiver ──────────────────────────────────────────

        private void RegisterUnlockReceiver()
        {
            _unlockReceiver = new ScreenUnlockReceiver();
            var filter = new IntentFilter();
            filter.AddAction(Intent.ActionScreenOn);
            filter.AddAction(Intent.ActionUserPresent); // ✅ Fix #4: also listen for actual unlock
            RegisterReceiver(_unlockReceiver, filter);
        }

        public override void OnDestroy()
        {
            _isRunning = false;
            IsRunning = false;

            if (_unlockReceiver != null)
            {
                UnregisterReceiver(_unlockReceiver);
                _unlockReceiver = null;
            }

            CancelAlertNotification();
            base.OnDestroy();
        }
    }
}
