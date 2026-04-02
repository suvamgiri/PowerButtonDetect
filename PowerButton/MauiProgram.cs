
using Microsoft.Extensions.Logging;
using PowerButton.Service;

namespace PowerButton
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });
#if ANDROID
            builder.Services.AddSingleton<IEmergencyService,
              PowerButton.Platforms.Android.Services.AndroidEmergencyService>();
#endif

            builder.Services.AddTransient<MainPage>();  // ✅
            builder.Services.AddTransient<AppShell>();  // ✅ Added
            builder.Services.AddTransient<App>();       // ✅ Added


#if DEBUG
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
