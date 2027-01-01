using ResolveIt.Core;
using ResolveIt.Preview;
using ResolveIt.UI;

// Desktop-browser preview of the phone screens, for development only.
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
var folder = builder.Configuration["DataFolder"] ?? Path.Combine(Path.GetTempPath(), "resolveit-preview");
builder.Services.AddSingleton(new AppState(new CaseStore(folder)));
builder.Services.AddSingleton<IPlatform>(new PreviewPlatform());
var app = builder.Build();
app.UseStaticFiles();
app.UseAntiforgery();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode().AddAdditionalAssemblies(typeof(Routes).Assembly);
app.Run();

sealed class PreviewPlatform : IPlatform
{
    public string TempFolder => Path.Combine(Path.GetTempPath(), "resolveit-preview-export");
    public Task ShareTextAsync(string title, string text) { Console.WriteLine($"SHARE TEXT: {title}"); return Task.CompletedTask; }
    public Task ShareFileAsync(string title, string path) { Console.WriteLine($"SHARE FILE: {path}"); return Task.CompletedTask; }
    public Task OpenLinkAsync(string url) { Console.WriteLine($"OPEN: {url}"); return Task.CompletedTask; }
}
