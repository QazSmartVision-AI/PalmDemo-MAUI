using PalmDemo.Controls;
using PalmDemo.Platform;

namespace PalmDemo;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp() =>
        MauiApp.CreateBuilder()
            .UseMauiApp<App>()
            .ConfigureMauiHandlers(handlers => handlers.AddHandler<PalmCameraView, PalmCameraViewHandler>())
            .Build();
}
