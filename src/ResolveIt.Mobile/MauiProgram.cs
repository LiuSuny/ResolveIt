using Microsoft.AspNetCore.Components.WebView.Maui;
using ResolveIt.Core;
using ResolveIt.UI;

namespace ResolveIt.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();

        var platform = new DevicePlatform();
        platform.ClearTemp(); // exports and shared copies do not outlive the session
        builder.Services.AddSingleton<IPlatform>(platform);
        builder.Services.AddSingleton(_ => new AppState(new CaseStore(Path.Combine(FileSystem.AppDataDirectory, "resolveit"))));
        return builder.Build();
    }
}

public sealed class App : Microsoft.Maui.Controls.Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var web = new BlazorWebView { HostPage = "wwwroot/index.html" };
        web.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(Routes) });
        // .NET 10 draws under the status bar by default; keep the web view inside the safe area.
        return new Window(new ContentPage { Content = web, SafeAreaEdges = SafeAreaEdges.All });
    }
}
