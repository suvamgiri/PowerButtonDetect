#if ANDROID
using PowerButton.Platforms.Android.Services;
#endif
using System;
using System.Collections.Generic;

#if ANDROID
using AndroidLog = Android.Util.Log;
#endif

namespace PowerButton.Service
{
    public static class EmergencyEngine
    {
        private static readonly HashSet<EmergencyType> _activeAlerts = new();
        private static bool _alertShown = false;

        // ✅ Fix #4: expose active state for ScreenUnlockReceiver and others
        public static bool IsArmed => _activeAlerts.Count > 0;
        public static bool IsAlertShown => _alertShown;

        public static bool IsActive(EmergencyType type)
        {
            lock (_activeAlerts)
            {
                return _activeAlerts.Contains(type);
            }
        }

        public static void TriggerEmergency(EmergencyType type)
        {
            Action pendingAction = null; // ✅ Fix #3: collect work to run outside the lock

            lock (_activeAlerts)
            {
                if (_alertShown)
                {
                    LogDebug($"Alert already shown — ignoring signal: {type}"); // ✅ Fix #1: log instead of silent return
                    return;
                }

                _activeAlerts.Add(type);
                LogDebug($"Signal received: {type}. Active count: {_activeAlerts.Count}");

                if (IsCritical(type))
                {
                    _alertShown = true;
                    pendingAction = () => FireAlert(type);
                }
                // ✅ Fix #2: comment explaining why Count >= 2 works correctly here
                // type was already added above, so Count >= 2 means at least 2 distinct signals
                else if (_activeAlerts.Count >= 2)
                {
                    _alertShown = true;
                    pendingAction = () => FireAlert(type);
                }
            }

            // ✅ Fix #3: execute Android calls outside the lock to prevent deadlocks
            pendingAction?.Invoke();
        }

        public static void Reset()
        {
            lock (_activeAlerts)
            {
                _activeAlerts.Clear();
                _alertShown = false;
                LogDebug("Engine reset.");
            }
        }

        private static bool IsCritical(EmergencyType type)
        {
            return type == EmergencyType.PowerButton
                || type == EmergencyType.Theft;
        }

        private static void FireAlert(EmergencyType cause)
        {
            LogDebug($"Triggering full screen alert. Cause: {cause}");

#if ANDROID
            EmergencyForegroundService.TriggerFullScreenEmergency(cause);
#endif
        }

        private static void LogDebug(string message)
        {
#if ANDROID
            AndroidLog.Debug("EmergencyEngine", message);
#else
            System.Diagnostics.Debug.WriteLine($"[EmergencyEngine] {message}");
#endif
        }
    }
}