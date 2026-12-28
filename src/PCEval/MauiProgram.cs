using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using PCEval.Services;
using PCEval.ViewModels;
using PCEval.Views;

namespace PCEval;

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
            })
            .ConfigureLifecycleEvents(events =>
            {
#if WINDOWS
                events.AddWindows(windows => windows.OnWindowCreated(window =>
                {
                    // Apply Mica backdrop on the Activated event so it runs after
                    // the WinUI window content tree is fully set up. Assigning a
                    // SystemBackdrop too early causes a WinUI failfast on some hosts.
                    window.Activated += ApplyMica;

                    static void ApplyMica(object sender, Microsoft.UI.Xaml.WindowActivatedEventArgs args)
                    {
                        var w = (Microsoft.UI.Xaml.Window)sender;
                        // Only once: this event also fires while the window is closing, and
                        // touching the window at that point crashes the app.
                        w.Activated -= ApplyMica;
                        if (!Microsoft.UI.Composition.SystemBackdrops.MicaController.IsSupported()) return;
                        try
                        {
                            w.SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop
                            {
                                Kind = Microsoft.UI.Composition.SystemBackdrops.MicaKind.Base
                            };
                        }
                        catch
                        {
                            // Backdrop assignment failed — ignore and keep default.
                        }
                    }
                }));
#endif
            });

        // Services
        builder.Services.AddSingleton<IDisplayService, DisplayService>();
        builder.Services.AddSingleton<IProcessorService, ProcessorService>();
        builder.Services.AddSingleton<ISystemInfoService, SystemInfoService>();
        builder.Services.AddSingleton<IPcSnapshotService, PcSnapshotService>();
        builder.Services.AddSingleton<IOemCatalogService, OemCatalogService>();

        // ViewModels
        builder.Services.AddTransient<OverviewViewModel>();
        builder.Services.AddTransient<MacLineupViewModel>();
        builder.Services.AddTransient<OemCompareViewModel>();

        // Views / Pages
        builder.Services.AddTransient<OverviewPage>();
        builder.Services.AddTransient<MacLineupPage>();
        builder.Services.AddTransient<OemComparePage>();

        builder.Services.AddTransient<AppShell>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
