using Android.App;
using Android.Content;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidButton = Android.Widget.Button;
using AndroidColor = Android.Graphics.Color;
using AndroidLog = Android.Util.Log;

namespace PowerButton.Platforms.Android
{
    [Activity(
    Theme = "@style/Theme.AppCompat",
    TurnScreenOn = true,
    NoHistory = false,         // ✅ Fix #2: keep activity in back stack for emergency
    Exported = false)]
    public class EmergencyAlertActivity : Activity
    {
        private CancellationTokenSource _cts;
        private TextView _countdownText;
        private const int TIMEOUT_SECONDS = 30;
        private bool _dismissed = false; // ✅ Fix #4: guard against double-finish

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

            // ✅ Fix #1: use modern API for showing over lock screen
            if (Build.VERSION.SdkInt >= (BuildVersionCodes)27)
            {
                SetTurnScreenOn(true);
                SetShowWhenLocked(true);  // ✅ Fix #6: actually show over lock screen
            }
            else
            {
                Window.AddFlags(WindowManagerFlags.KeepScreenOn
                    | WindowManagerFlags.TurnScreenOn
                    | WindowManagerFlags.ShowWhenLocked);
            }

            Window.AddFlags(WindowManagerFlags.KeepScreenOn);

            var layout = new LinearLayout(this)
            {
                Orientation = Orientation.Vertical,
            };
            layout.SetGravity(GravityFlags.Center);
            layout.SetBackgroundColor(AndroidColor.ParseColor("#CC0000"));
            layout.SetPadding(40, 80, 40, 80);

            var title = new TextView(this);
            title.Text = "🚨 Emergency Alert";
            title.TextSize = 28f;
            title.SetTextColor(AndroidColor.White);
            title.Gravity = GravityFlags.Center;
            layout.AddView(title);

            var subtitle = new TextView(this);
            subtitle.Text = "Are you safe?";
            subtitle.TextSize = 18f;
            subtitle.SetTextColor(AndroidColor.White);
            subtitle.Gravity = GravityFlags.Center;
            var subParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WrapContent,
                ViewGroup.LayoutParams.WrapContent);
            subParams.SetMargins(0, 24, 0, 16);
            subtitle.LayoutParameters = subParams;
            layout.AddView(subtitle);

            _countdownText = new TextView(this);
            _countdownText.Text = $"Auto-alert in {TIMEOUT_SECONDS}s...";
            _countdownText.TextSize = 14f;
            _countdownText.SetTextColor(AndroidColor.ParseColor("#FFCCCC"));
            _countdownText.Gravity = GravityFlags.Center;
            var countParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.WrapContent,
                ViewGroup.LayoutParams.WrapContent);
            countParams.SetMargins(0, 0, 0, 40);
            _countdownText.LayoutParameters = countParams;
            layout.AddView(_countdownText);

            var safeBtn = new AndroidButton(this);
            safeBtn.Text = "✅  I am Safe";
            safeBtn.TextSize = 18f;
            safeBtn.SetBackgroundColor(AndroidColor.ParseColor("#2ECC71"));
            safeBtn.SetTextColor(AndroidColor.White);
            var safeBtnParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent, 120);
            safeBtnParams.SetMargins(0, 0, 0, 24);
            safeBtn.LayoutParameters = safeBtnParams;
            safeBtn.Click += OnSafeClicked;
            layout.AddView(safeBtn);

            var helpBtn = new AndroidButton(this);
            helpBtn.Text = "🆘  Need Help!";
            helpBtn.TextSize = 18f;
            helpBtn.SetBackgroundColor(AndroidColor.ParseColor("#E74C3C"));
            helpBtn.SetTextColor(AndroidColor.White);
            var helpBtnParams = new LinearLayout.LayoutParams(
                ViewGroup.LayoutParams.MatchParent, 120);
            helpBtn.LayoutParameters = helpBtnParams;
            helpBtn.Click += OnNeedHelpClicked;
            layout.AddView(helpBtn);

            SetContentView(layout);
            StartCountdown();
        }

        private void StartCountdown()
        {
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            Task.Run(async () =>
            {
                try // ✅ Fix #3: catch TaskCanceledException from Task.Delay
                {
                    for (int i = TIMEOUT_SECONDS; i > 0; i--)
                    {
                        token.ThrowIfCancellationRequested();

                        int secondsLeft = i;
                        RunOnUiThread(() =>
                        {
                            if (!_dismissed) // ✅ Fix #4: don't update UI after dismiss
                                _countdownText.Text = $"Auto-alert in {secondsLeft}s...";
                        });

                        await Task.Delay(1000, token);
                    }

                    token.ThrowIfCancellationRequested();

                    RunOnUiThread(() =>
                    {
                        if (!_dismissed) OnNoResponse();
                    });
                }
                catch (System.OperationCanceledException)
                {
                    // ✅ Expected — user tapped a button or activity was destroyed
                }
                catch (Exception ex)
                {
                    AndroidLog.Error("Emergency", $"Countdown error: {ex.Message}");
                }
            }, token);
        }

        private void OnNoResponse()
        {
            AndroidLog.Debug("Emergency", "No response in 30s — triggering auto alert!");
            // TODO: send SMS, call API, notify contacts etc.
            DismissAndFinish();
        }

        private void OnSafeClicked(object sender, EventArgs e)
        {
            AndroidLog.Debug("Emergency", "User marked SAFE");
            // TODO: send "safe" status to your server/contacts
            DismissAndFinish();
        }

        private void OnNeedHelpClicked(object sender, EventArgs e)
        {
            AndroidLog.Debug("Emergency", "User needs HELP");
            // TODO: send "need help" alert + GPS to contacts/server
            DismissAndFinish();
        }

        private void DismissAndFinish()
        {
            if (_dismissed) return; // ✅ Fix #5: guard double-cancel/finish
            _dismissed = true;

            _cts?.Cancel();

            var manager = GetSystemService(NotificationService) as NotificationManager;
            manager?.Cancel(9999);

            Finish();
        }

        protected override void OnDestroy()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            base.OnDestroy();
        }
    }
}