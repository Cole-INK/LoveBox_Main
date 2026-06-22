using Microsoft.Extensions.Logging;

namespace LoveBox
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
                });

            builder.Services.AddMauiBlazorWebView();

            // Local offline-first persistence (single source of truth for all pages
            // and the future LoveboxSyncService).
            builder.Services.AddSingleton<Services.ILocalStore, Services.JsonLocalStore>();

            // Local mock assistant. It also fulfils IPorukaGenerator, so swapping the
            // mock for a real Gemini-backed generator later is a one-line change here.
            builder.Services.AddSingleton<Services.LokalniAsistent>();
            builder.Services.AddSingleton<Services.IPorukaGenerator>(
                sp => sp.GetRequiredService<Services.LokalniAsistent>());

            // Client-side aggregator that packs all local stores into one payload,
            // ready for the future lovebox.api backend (transport not yet wired).
            builder.Services.AddSingleton<Services.ILoveboxSyncService, Services.LoveboxSyncService>();
#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
